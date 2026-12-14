using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>Campus Living CL8: the pure move-in rules. Hand-calculated figures are in docs/kpi-fixtures.md section 44.</summary>
public class MoveInTests
{
    private static ReadinessItem Item(string code) => ReadinessRules.Find(code)!;

    [Fact]
    public void Catalogue_has_unique_codes_known_groups_and_seven_required_items()
    {
        Assert.Equal(ReadinessRules.Items.Count, ReadinessRules.Items.Select(i => i.Code).Distinct().Count());
        Assert.All(ReadinessRules.Items, i => Assert.Contains(ReadinessRules.Groups, g => g.Code == i.Group));
        Assert.Equal(7, ReadinessRules.Items.Count(i => i.Required));
    }

    [Fact]
    public void Progress_is_required_items_done_over_required_and_rounds_half_away_from_zero()
    {
        Assert.Equal(new ReadinessProgress(0, 7, 0), ReadinessRules.Progress(new Dictionary<string, string>()));
        var two = new Dictionary<string, string> { ["confirm-details"] = "SUBMITTED", ["lease-signature"] = "SUBMITTED", ["payment-setup"] = "STARTED" };
        var p = ReadinessRules.Progress(two);
        Assert.Equal(2, p.Done);
        Assert.Equal(29, p.Percent);   // 200 / 7 = 28.57
        Assert.False(p.Ready);
        var three = new Dictionary<string, string>(two) { ["emergency-contact"] = "SUBMITTED" };
        Assert.Equal(43, ReadinessRules.Progress(three).Percent); // 300 / 7 = 42.86
    }

    [Fact]
    public void An_optional_item_never_counts_and_all_required_done_is_ready()
    {
        var all = ReadinessRules.Items.Where(i => i.Required).ToDictionary(i => i.Code, _ => "VERIFIED");
        all["student-status"] = "SUBMITTED";
        var p = ReadinessRules.Progress(all);
        Assert.Equal(new ReadinessProgress(7, 7, 100), p);
        Assert.True(p.Ready);
    }

    [Fact]
    public void A_task_is_completed_once_and_a_document_goes_through_the_portal()
    {
        Assert.Equal(["COMPLETE"], ReadinessRules.Allowed(Item("confirm-details"), "NOT_STARTED"));
        Assert.Equal(["RESET"], ReadinessRules.Allowed(Item("confirm-details"), "SUBMITTED"));
        Assert.Equal(["START"], ReadinessRules.Allowed(Item("lease-signature"), "NOT_STARTED"));
        Assert.Equal(["COMPLETE", "RESET"], ReadinessRules.Allowed(Item("lease-signature"), "STARTED"));
        var back = ReadinessRules.Apply(Item("lease-signature"), "STARTED", "COMPLETE", null, "SIM-ABC123");
        Assert.True(back.Ok);
        Assert.Equal("SUBMITTED", back.Status);
        Assert.Equal("SIM-ABC123", back.Reference);
        Assert.False(ReadinessRules.Apply(Item("lease-signature"), "NOT_STARTED", "COMPLETE", null, "SIM-ABC123").Ok);
    }

    [Fact]
    public void Staff_verified_items_cannot_be_changed_by_the_resident()
    {
        Assert.Empty(ReadinessRules.Allowed(Item("renters-insurance"), "VERIFIED"));
        var step = ReadinessRules.Apply(Item("renters-insurance"), "VERIFIED", "RESET", null, "");
        Assert.False(step.Ok);
        Assert.Contains("verified", step.Reason);
    }

    [Theory]
    [InlineData("POL-48213", true)]
    [InlineData("abc", false)]
    [InlineData("has space", false)]
    [InlineData("a-very-long-reference-code-over-the-limit", false)]
    [InlineData("12 345", false)]
    [InlineData(null, false)]
    public void A_reference_is_a_short_code(string? code, bool valid) => Assert.Equal(valid, ReadinessRules.ValidReference(code));

    [Fact]
    public void A_reference_is_trimmed_and_upper_cased_and_replaces_an_earlier_one()
    {
        var step = ReadinessRules.Apply(Item("guarantor"), "SUBMITTED", "REFERENCE", "  gr-1234 ", "");
        Assert.True(step.Ok);
        Assert.Equal("GR-1234", step.Reference);
        Assert.False(ReadinessRules.Apply(Item("guarantor"), "NOT_STARTED", "REFERENCE", "x", "").Ok);
    }

    [Fact]
    public void Inspection_needs_a_note_for_a_defect_and_only_sample_photos()
    {
        Assert.Null(InspectionCatalog.Check("kitchen", "OK", null, null));
        Assert.Equal("note", InspectionCatalog.Check("kitchen", "DEFECT", null, null)?.Field);
        Assert.Equal("note", InspectionCatalog.Check("kitchen", "DEFECT", "no", null)?.Field);
        Assert.Null(InspectionCatalog.Check("kitchen", "DEFECT", "Tap drips", "SAMPLE-LEAK"));
        Assert.Equal("photoCode", InspectionCatalog.Check("kitchen", "DEFECT", "Tap drips", "photo.jpg")?.Field);
        Assert.Equal("area", InspectionCatalog.Check("garage", "OK", null, null)?.Field);
        Assert.Equal("condition", InspectionCatalog.Check("kitchen", "BAD", null, null)?.Field);
        Assert.Equal("note", InspectionCatalog.Check("kitchen", "DEFECT", new string('x', 201), null)?.Field);
    }

    [Fact]
    public void Inspection_is_complete_only_when_every_area_has_an_answer()
    {
        var all = InspectionCatalog.Areas.Select(a => a.Code).ToList();
        Assert.True(InspectionCatalog.Complete(all));
        Assert.False(InspectionCatalog.Complete(all.Skip(1)));
        Assert.Equal(8, all.Count);
    }

    [Fact]
    public void Pass_codes_are_readable_business_codes()
    {
        var code = ArrivalRules.PassCode(new byte[] { 0, 1, 2, 3, 4, 5, 6, 7 });
        Assert.Matches("^FP-[A-HJ-NP-Z2-9]{6}$", code);
        Assert.Matches("^SIM-[A-HJ-NP-Z2-9]{6}$", ArrivalRules.Receipt(new byte[] { 9, 8, 7, 6, 5, 4, 3, 2 }));
        Assert.Equal(0, ArrivalRules.Remaining(3, 5));
        Assert.Equal(2, ArrivalRules.Remaining(5, 3));
    }
}
