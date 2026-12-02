using System.IO;
using CatgirlStudio.App.Studio;
using CatgirlStudio.Core;

namespace CatgirlStudio.App;

/// <summary>--fake --selftest FILE: walks the main flow through the real window and writes what
/// happened to FILE, plus a picture of the window to FILE.png. Nothing is charged (test mode).</summary>
internal static class SelfTest
{
    public static async Task Run(MainWindow window, string report)
    {
        var log = new List<string>();
        var wb = window.Bench;
        var st = window.Studio;
        string Wears() => wb.Result.Text.Split('\n').First(l => l.StartsWith("An adult")).Split("She wears ")[1].Split(". ")[0];
        try
        {
            wb.SelectPrefab("mascote");
            log.Add("format after Mascote: " + wb.Sel.Values["format"]);

            // outfit engine: pieces mode, a hoodie opens hood and sleeves; trousers hide the socks
            wb.SetOutfit("outfit.mode", "pieces");
            wb.SetOutfit("outfit.top", "hoodie");
            wb.SetOutfit("outfit.top.hood", "up");
            wb.SetOutfit("outfit.top.color", "lavender");
            log.Add("pieces, hoodie: slots " + string.Join(",", wb.Outfit.State(wb.Sel).Select(s => s.Slot.Id + "=" + s.Piece.Id + "[" + string.Join("/", s.Props.Select(p => p.Key)) + "]")));
            log.Add("  wears: " + Wears());
            wb.SetOutfit("outfit.bottom", "trousers");
            log.Add("trousers -> socks slot shown: " + wb.Outfit.State(wb.Sel).Any(s => s.Slot.Id == "legs"));
            wb.SetOutfit("outfit.bottom", "pleatedstripe");
            wb.SetOutfit("outfit.legs", "thighstripe");
            log.Add("striped skirt + socks -> wears: " + Wears());
            // at home: a cropped top switches the modesty rule, a regular one switches it back
            string Rule() => wb.Result.Text.Split('\n').First(l => l.Contains("non-revealing") || l.Contains("homewear"));
            wb.SetOutfit("outfit.top", "croptee");
            wb.SetOutfit("outfit.bottom", "highwaist");
            log.Add("cropped tee + sweatpants -> wears: " + Wears());
            log.Add("  rule: " + Rule());
            wb.SetOutfit("outfit.top", "hoodie");
            log.Add("back to the hoodie -> rule: " + Rule() + " | fields counted: " + wb.Result.Used.Count + ", modesty is a field: " + wb.Result.Used.Contains(OutfitEngine.ModestyVar));
            wb.SetOutfit("outfit.mode", "ready");
            wb.SetOutfit("outfit.full", "cropjamas");
            log.Add("ready cropjamas -> wears: " + Wears() + " | socks slot: " + wb.Outfit.State(wb.Sel).Any(s => s.Slot.Id == "legs"));
            log.Add("  rule: " + Rule());
            wb.SetOutfit("outfit.mode", "pieces");
            wb.SetOutfit("outfit.bottom", "pleatedstripe");
            wb.SetOutfit("outfit.legs", "thighstripe");
            wb.SetValue("theme", "idol");
            wb.SetOutfit("outfit.mode", "ready");
            log.Add("idol style offers: " + string.Join(",", wb.Outfit.Offered("full", wb.Sel).Where(p => p.Theme != null).Select(p => p.Id)));
            wb.SetOutfit("outfit.full", "theme-idol");
            log.Add("  wears: " + Wears());
            wb.SetValue("theme", "none");
            log.Add("style back to none -> outfit falls back to: " + wb.Outfit.PieceIn("full", wb.Sel).Id);

            var acc = wb.Catalog.Vars["accessory"];
            wb.ToggleOption("accessory", acc.Find("choker")!);
            wb.ToggleOption("accessory", acc.Find("glasses")!);
            wb.ToggleOption("accessory", acc.Find("scarf")!); // same slot as the choker
            log.Add("accessories (choker, glasses, then scarf): " + string.Join(",", wb.Sel.Lists["accessory"]));

            await st.Generate();
            log.Add("generate -> " + st.Message + " | " + st.Current?.Id + " " + st.Current?.ShownSize);
            var first = st.Current!;

            wb.SetValue("eyeColor", "amber");
            wb.SetOutfit("outfit.full.main", "navy");
            log.Add("edit request: " + wb.EditRequest().Text.Replace("\n", " / "));
            await st.ApplyEdit();
            log.Add("apply edit -> " + st.Message + " | parent " + st.Current?.Parent + " | prompt starts: " + st.Current?.Prompt[..30]);

            st.Pick(first);
            log.Add("picked the first image -> eyes " + wb.Sel.Values["eyeColor"] + ", main color " + wb.Sel.Values.GetValueOrDefault("outfit.full.main") + ", nothing to edit: " + (wb.EditRequest().Text.Length == 0));

            wb.SelectPrefab("esc-carteira");
            log.Add("school pose -> format " + wb.Sel.Values["format"] + ", outfit " + wb.Outfit.PieceIn("full", wb.Sel).Id);
            wb.SetValue("format", "wide");
            await st.Generate();
            log.Add("wide wallpaper -> saved " + st.Current?.ShownSize);

            if (Upscaler.Find() is not null)
            {
                st.Pick(first);
                foreach (var (scale, tta) in new[] { (2, false), (4, false), (2, true) })
                {
                    var started = DateTime.Now;
                    await st.UpscaleWith(scale, tta);
                    var file = Path.Combine(Path.GetDirectoryName(first.Path)!, $"{scale}x" + (tta ? "-tta" : ""), Path.GetFileName(first.Path));
                    if (File.Exists(file))
                    {
                        var p = Png.Read(file);
                        log.Add($"{scale}x{(tta ? " TTA" : "")} -> {p.Width}x{p.Height}, alpha {ImageOps.MinAlpha(p.Bgra)}..{ImageOps.MaxAlpha(p.Bgra)}, {(int)(DateTime.Now - started).TotalSeconds} s");
                    }
                    else log.Add($"{scale}x{(tta ? " TTA" : "")} -> " + st.Message);
                }
            }
            else log.Add("upscale -> skipped (Real-ESRGAN not found)");

            for (var i = 0; i < 20; i++) wb.RandomizeAll(); // must not trip over the modesty placeholder
            log.Add("roll everything 20 times -> ok");

            // picked colors: "name (#HEX)" in the prompt, named in the quick edit, kept by a favorite
            wb.SelectPrefab("mascote");
            wb.SetOutfit("outfit.mode", "pieces");
            wb.SetOutfit("outfit.top", "hoodie");
            wb.SetValue("accentColor", "teal");
            wb.MarkSent();
            wb.SetOutfit("outfit.top.color", "#C8A2C8");
            wb.SetValue("hairColor", "#7FB3D5");
            log.Add("picked colors -> wears: " + Wears());
            log.Add("  character: " + wb.Result.Text.Split('\n').First(l => l.StartsWith("An adult")).Split(". ")[0]);
            log.Add("  edit: " + wb.EditRequest().Text.Split('\n').Where(l => l.StartsWith("- ")).Aggregate((a, b) => a + " / " + b));
            wb.SaveFavorite("cores escolhidas");
            wb.SetValue("hairColor", "black");
            wb.LoadSelection(wb.Favorites[0].Selection);
            log.Add("  favorite back -> hair " + wb.Sel.Values["hairColor"] + ", top " + wb.Sel.Values["outfit.top.color"]);
            wb.DeleteFavorite(wb.Favorites[0]);

            // hand-edited prompt: generate sends it, a field change marks it outdated, the image brings it back
            const string Extra = "Extra: a tiny star sticker on her cheek.";
            wb.EditPrompt(wb.Result.Text + "\n\n" + Extra);
            log.Add("hand edit -> manual: " + (wb.ManualPrompt != null) + ", outdated: " + wb.ManualOutdated);
            await st.Generate();
            var edited = st.Current!;
            log.Add("  generated with it: " + edited.Prompt.EndsWith(Extra) + ", marked hand-edited: " + edited.HandEdited);
            wb.SetValue("eyeColor", "red");
            log.Add("  eyes changed -> outdated: " + wb.ManualOutdated + ", still the edited text: " + wb.PromptText.EndsWith(Extra));
            wb.UseBuiltPrompt();
            log.Add("  back to built -> manual: " + (wb.ManualPrompt != null) + ", red eyes in it: " + wb.PromptText.Contains("crimson"));
            st.Pick(edited);
            log.Add("  picked that image -> edited text back: " + (wb.ManualPrompt == edited.Prompt) + ", outdated: " + wb.ManualOutdated);
            wb.UseBuiltPrompt();
            wb.EditPrompt(wb.Result.Text); // typing it back to the built text is no edit at all
            log.Add("  typed back to the built text -> manual: " + (wb.ManualPrompt != null));

            // a hand edit of the quick-edit request is what gets applied
            wb.SetValue("eyeColor", wb.Sel.Values["eyeColor"] == "amber" ? "violet" : "amber"); // always a change, whatever the dice left
            log.Add("  baseline eyes " + wb.Baseline?.Values.GetValueOrDefault("eyeColor") + ", now " + wb.Sel.Values["eyeColor"] + ", request length " + wb.EditRequest().Text.Length);
            window.Prompt.TypeEdit(wb.EditRequest().Text.Replace("Do not change anything else.", "- eye shine: add a small heart-shaped highlight\nDo not change anything else."));
            await st.ApplyEdit();
            log.Add("  applied hand-edited request -> " + st.Current!.Prompt.Contains("heart-shaped highlight") + " | " + st.Message + " | box: " + window.Prompt.EditText.Replace("\n", " / "));

            // wardrobe by parts and "an" before a vowel, hair by parts, a new scenario, the body fields
            wb.UseBuiltPrompt();
            wb.SelectPrefab("retrato");
            wb.SetOutfit("outfit.mode", "pieces");
            wb.SetOutfit("outfit.top", "buildblouse");
            wb.SetOutfit("outfit.top.fit", "oversized");
            wb.SetOutfit("outfit.top.color", "sage");
            wb.SetOutfit("outfit.top.fabric", "linen");
            wb.SetOutfit("outfit.top.sleeve", "bishop");
            wb.SetOutfit("outfit.top.trim", "embroidery");
            wb.SetOutfit("outfit.bottom", "buildskirt");
            wb.SetOutfit("outfit.bottom.skirtShape", "circle");
            wb.SetOutfit("outfit.bottom.fabric", "corduroy");
            wb.SetOutfit("outfit.bottom.skirtLength", "midi");
            wb.SetOutfit("outfit.outer", "none");
            log.Add("built pieces -> wears: " + Wears());
            wb.SetOutfit("outfit.top", "blouse");
            wb.SetOutfit("outfit.top.color", "olive");
            wb.SetOutfit("outfit.bottom", "buildpants");
            wb.SetOutfit("outfit.bottom.pantsCut", "wide");
            log.Add("  olive blouse, built trousers -> wears: " + Wears());
            string Character() => wb.Result.Text.Split('\n').First(l => l.StartsWith("An adult"));
            wb.SetValue("hairStyle", "build");
            wb.SetValue("hairShape", "fishtail");
            wb.SetValue("hairLength", "waist");
            wb.SetValue("hairTexture", "silky");
            wb.SetValue("bangs", "seethrough");
            wb.SetValue("hairStyling", "framing");
            log.Add("hair by parts -> " + Character().Split(". ")[0]);
            foreach (var body in new[] { "height", "build", "proportions" }) wb.SetValue(body, "notset"); // the dice above may have set them
            log.Add("  body unset -> no body sentence: " + !Character().Contains("She is") + ", fields shown: " + string.Join(",", wb.Result.Used.Where(u => u is "height" or "build" or "proportions")));
            wb.MarkSent();
            wb.SetValue("height", "petite");
            wb.SetValue("build", "soft");
            wb.SetValue("proportions", "anime");
            log.Add("body -> " + string.Join(" ", Character().Split(". ").Where(s => s.StartsWith("She is") || s.StartsWith("She has"))));
            log.Add("  quick edit names: " + string.Join(", ", wb.EditRequest().Changes.Select(c => c.Label)));
            wb.SetValue("background", "aquarium");
            log.Add("scenario -> " + wb.Result.Text.Split('\n')[0]);
            await Task.Delay(300);
            App.Snap(window.Sheet, report + "-sheet.png");

            // a long list: group headers and the search box
            var bg = window.Sheet.ComboFor("background")!;
            var headers = bg.Items.Cast<System.Windows.Controls.ComboBoxItem>().Count(i => i.Tag == Views.ComboSearch.Header);
            log.Add($"background list -> {headers} groups | 'praia': {Views.ComboSearch.Filter(bg, "praia")} | 'escola' (a group): {Views.ComboSearch.Filter(bg, "escola")} | 'cafe' without the accent: {Views.ComboSearch.Filter(bg, "cafe")} | 'zzz': {Views.ComboSearch.Filter(bg, "zzz")}");
            Views.ComboSearch.Filter(bg, "");
            bg.IsDropDownOpen = true;
            await Task.Delay(600);
            if (bg.Template.FindName("Search", bg) is System.Windows.Controls.TextBox search) search.Text = "parque";
            await Task.Delay(400);
            if (bg.Template.FindName("PART_Popup", bg) is System.Windows.Controls.Primitives.Popup { Child: System.Windows.FrameworkElement list }) App.Snap(list, report + "-search.png");
            bg.IsDropDownOpen = false;
            await Task.Delay(300);
            var hair = window.Sheet.ComboFor("hairShape")!;
            hair.IsDropDownOpen = true;
            await Task.Delay(600);
            if (hair.Template.FindName("PART_Popup", hair) is System.Windows.Controls.Primitives.Popup { Child: System.Windows.FrameworkElement hairList }) App.Snap(hairList, report + "-hair-list.png");
            hair.IsDropDownOpen = false;

            // batch: an expression set and three copies as new images, one forced failure retried on
            // its own, then expression edits of a chosen image; every image carries the batch id
            wb.UseBuiltPrompt();
            wb.SelectPrefab("retrato");
            var q = st.Batch;
            var fake = (FakeImages)st.Gen.Api;
            var bw = st.ShowBatch();
            bw.PickAndAdd(Variants.Expression, ["happy", "pout", "teary"]);
            bw.PickAndAdd(Variants.Repeat, []);
            log.Add("batch planned: " + string.Join(" | ", q.Jobs.Select(j => $"{j.Number} {j.Kind}: {j.Label}")));
            log.Add("  expression prompts all different: " + (q.Jobs.Take(3).Select(j => j.Prompt).Distinct().Count() == 3) + " | run button: " + bw.RunLabel);
            await Task.Delay(500);
            App.Snap(bw, report + "-batch-planned.png");
            fake.FailNext = 1;
            q.Start(st.Model, st.Quality);
            log.Add("  started -> running " + q.Count(JobState.Running) + ", queued " + q.Count(JobState.Queued));
            await Task.Delay(2000); // the first two are in, the next two are generating
            App.Snap(bw, report + "-batch-running.png");
            App.Snap(st, report + "-studio-running.png");
            await Until(() => !q.Busy);
            var failed = q.Jobs.Where(j => j.State == JobState.Failed).ToList();
            log.Add("  finished -> done " + q.Count(JobState.Done) + ", failed " + failed.Count + ": " + failed.FirstOrDefault()?.Error + " | run button: " + bw.RunLabel);
            bw.SelectJob(failed[0]);
            await Task.Delay(400);
            App.Snap(bw, report + "-batch-failed.png");
            q.Retry(failed[0], st.Model, st.Quality);
            await Until(() => !q.Busy);
            log.Add("  retried that one -> done " + q.Count(JobState.Done) + "/" + q.Jobs.Count +
                ", files saved: " + q.Jobs.All(j => j.Image is { } i && File.Exists(i.Path)) +
                ", tagged with batch " + q.Id + ": " + q.Jobs.All(j => j.Image?.BatchId == q.Id) +
                ", spent " + Pricing.Money(q.Spent, true));

            var happy = q.Jobs[0].Image!;
            st.Pick(happy);
            q.Clear();
            bw.UseEdits(true);
            bw.PickAndAdd(Variants.Expression, ["happy", "surprised", "shy"]);
            log.Add("edits of the chosen image -> " + bw.Said + " | " + string.Join(" | ", q.Jobs.Select(j => $"{j.Kind}: {j.Label}")));
            log.Add("  request: " + q.Jobs[0].Prompt.Replace("\n", " / "));
            q.Start(st.Model, st.Quality);
            await Until(() => !q.Busy);
            log.Add("  done -> " + string.Join(", ", q.Jobs.Select(j => $"{j.State} {j.Image?.Kind} from the chosen one: {j.Image?.Parent == happy.Id}")));
            bw.SelectJob(q.Jobs[0]);
            await Task.Delay(500);
            App.Snap(bw, report + "-batch-edits.png");
            bw.UseEdits(false);
            bw.Hide();

            // layout: a wide window splits the character sheet in two blocks
            log.Add("window " + (int)window.ActualWidth + " px -> two blocks: " + window.Sheet.TwoBlocks);
            window.Width = 2400;
            await Task.Delay(700);
            log.Add("window " + (int)window.ActualWidth + " px -> two blocks: " + window.Sheet.TwoBlocks);
            App.Snap(window, report + "-wide.png");
            var picker = Views.ColorPicker.ForTest(window, "#C8A2C8");
            picker.Show();
            await Task.Delay(500);
            App.Snap(picker, report + "-picker.png");
            picker.Close();
        }
        catch (Exception e)
        {
            log.Add("EXCEPTION " + e);
        }
        await Task.Delay(500);
        App.Snap(window, report + ".png");
        File.WriteAllLines(report, log);
        window.Close();
    }

    static async Task Until(Func<bool> done, int seconds = 60)
    {
        var end = DateTime.Now.AddSeconds(seconds);
        while (!done() && DateTime.Now < end) await Task.Delay(150);
    }
}
