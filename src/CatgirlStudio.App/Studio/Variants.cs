using System.Text.Json;
using System.Text.Json.Nodes;
using CatgirlStudio.Core;

namespace CatgirlStudio.App.Studio;

/// <summary>One value a batch can vary to: an expression, a pose, a background, a ready outfit.</summary>
internal sealed record VariantOption(string Id, string Label, string? Group = null);

/// <summary>The jobs one "Adicionar" makes, and how many picks it left out because, as edits
/// of the chosen image, they would change nothing.</summary>
internal sealed record VariantPlan(IReadOnlyList<BatchJob> Jobs, int Skipped);

/// <summary>
/// What a batch can vary. Every variation starts from the fields on screen and changes one
/// thing; "Repetir" sends the same prompt again for different takes. A variation is either a
/// new image (the prompt built from its fields) or an edit of the chosen image that asks for
/// that one change, which keeps the face and the rest of the picture.
/// </summary>
internal static class Variants
{
    public const string Expression = "expression", Pose = "pose", Background = "background", Outfit = "outfit",
        Repeat = "repeat", AsShown = "current";

    public static readonly (string Id, string Name)[] Axes =
        [(Expression, "Expressão"), (Pose, "Pose"), (Background, "Fundo"), (Outfit, "Roupa"), (Repeat, "Repetir")];

    public static string NameOf(string axis) => Axes.FirstOrDefault(a => a.Id == axis).Name ?? "Como está";

    /// <summary>Expressions that read clearly apart, for an NPC's set.</summary>
    public static readonly string[] NpcKit = ["sweet", "happy", "surprised", "pout", "teary", "shy", "determined"];

    /// <summary>The values the axis offers for the fields on screen (style outfits only with their style).</summary>
    public static IReadOnlyList<VariantOption> Options(Workbench wb, string axis) => axis switch
    {
        Expression or Background => wb.Catalog.Vars[axis].Options.Select(o => new VariantOption(o.Id, o.Pt, o.Field("group"))).ToList(),
        Pose => wb.Catalog.Prefabs.Select(p => new VariantOption(p.Id, p.Name, p.Category)).ToList(),
        Outfit => wb.Outfit.Offered("full", wb.Sel)
            .Select(p => new VariantOption(p.Id, p.Pt, p.Theme is not null ? "Do estilo" : p.Group ?? "Do dia a dia")).ToList(),
        _ => []
    };

    /// <summary>The value on screen now, or null.</summary>
    public static string? CurrentId(Workbench wb, string axis) => axis switch
    {
        Pose => wb.Sel.PrefabId,
        Outfit => wb.Outfit.Mode(wb.Sel).Id == "ready" ? wb.Outfit.PieceIn("full", wb.Sel).Id : null,
        Expression or Background => wb.Sel.Values.GetValueOrDefault(axis),
        _ => null
    };

    /// <summary>Why the axis cannot vary the setup on screen right now, or null when it can.</summary>
    public static string? Unavailable(Workbench wb, string axis, bool editing) => axis switch
    {
        Repeat when editing => "Repetir faz imagens novas com o mesmo prompt. Para isso, escolha “Imagens novas” acima.",
        Expression or Background when !wb.Result.Used.Contains(axis) => "A pose atual não usa este campo no prompt, então as imagens sairiam iguais.",
        Outfit when !wb.Result.Used.Contains(OutfitEngine.Var) => "A pose atual não descreve a roupa no prompt.",
        _ => null
    };

    /// <summary>The fields on screen with this one value changed.</summary>
    public static Selection Apply(Workbench wb, string axis, string id)
    {
        if (axis == Pose) return wb.WithPose(id);
        var s = wb.Sel.Clone();
        if (axis == Outfit)
        {
            s.Values["outfit.mode"] = "ready";
            s.Values["outfit.full"] = id;
        }
        else s.Values[axis] = id;
        return s;
    }

    /// <summary>A job per picked value, in the axis's order. With a source image they are edits of
    /// it; a value the image already has is left out.</summary>
    public static VariantPlan Build(Workbench wb, string axis, IEnumerable<string> picked, StoredImage? source)
    {
        var name = NameOf(axis);
        var from = source is null ? null : SourceSelection(wb, source);
        var wanted = picked.ToHashSet();
        var jobs = new List<BatchJob>();
        var skipped = 0;
        foreach (var opt in Options(wb, axis).Where(o => wanted.Contains(o.Id)))
        {
            var sel = Apply(wb, axis, opt.Id);
            if (from is null)
            {
                jobs.Add(new BatchJob { Axis = axis, Kind = name, Label = opt.Label, Selection = sel, Prompt = wb.Engine.Build(sel).Text });
                continue;
            }
            var request = wb.Engine.EditRequest(from, sel);
            if (request.Text.Length == 0) { skipped++; continue; }
            jobs.Add(new BatchJob { Axis = axis, Kind = name + " · ajuste", Label = opt.Label, Selection = sel, Prompt = request.Text, Source = source });
        }
        return new VariantPlan(jobs, skipped);
    }

    /// <summary>The setup exactly as on screen: the prompt as it reads (hand edit included), or,
    /// with a source image, the quick edit from that image to the fields on screen.</summary>
    public static VariantPlan AsIs(Workbench wb, StoredImage? source)
    {
        var sel = wb.Sel.Clone();
        if (source is null)
            return new VariantPlan([new BatchJob
            {
                Axis = AsShown, Kind = "Como está na tela", Label = wb.Prefab.Name, Selection = sel,
                Prompt = wb.PromptText, HandEdited = wb.ManualPrompt is not null
            }], 0);
        var from = SourceSelection(wb, source);
        var request = from is null ? "" : wb.Engine.EditRequest(from, sel).Text;
        return request.Length == 0
            ? new VariantPlan([], 1)
            : new VariantPlan([new BatchJob { Axis = AsShown, Kind = "Ajuste da tela", Label = wb.Prefab.Name, Selection = sel, Prompt = request, Source = source }], 0);
    }

    /// <summary>The same prompt n times, for different takes of one setup.</summary>
    public static IReadOnlyList<BatchJob> Copies(Workbench wb, int n) =>
        Enumerable.Range(1, n).Select(i => new BatchJob
        {
            Axis = Repeat, Kind = $"Cópia {i} de {n}", Label = wb.Prefab.Name, Selection = wb.Sel.Clone(),
            Prompt = wb.PromptText, HandEdited = wb.ManualPrompt is not null
        }).ToList();

    /// <summary>The fields an image was made with, filled in the way picking it fills them; null
    /// for an image saved without them.</summary>
    public static Selection? SourceSelection(Workbench wb, StoredImage img)
    {
        if (img.Selection is not JsonNode node) return null;
        using var doc = JsonDocument.Parse(node.ToJsonString());
        return wb.Resolve(Selection.FromJson(doc.RootElement, wb.Engine));
    }

    /// <summary>What already changed on screen since the image, which every edit carries along.</summary>
    public static IReadOnlyList<EditChange> PendingChanges(Workbench wb, StoredImage img) =>
        SourceSelection(wb, img) is { } from ? wb.Engine.EditRequest(from, wb.Sel).Changes : [];
}
