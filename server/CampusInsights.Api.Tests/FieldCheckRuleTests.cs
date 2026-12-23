using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

/// <summary>Field mode (V5e).</summary>
public class FieldCheckRuleTests
{
    private static List<(string?, string?)> All(string kind, string answer) => FieldCheckRules.Find(kind)!.Items.Select(i => ((string?)i.Code, (string?)answer)).ToList();

    [Fact]
    public void A_check_answers_every_item_with_its_own_kind_of_answer()
    {
        Assert.Empty(FieldCheckRules.Problems(FieldCheckRules.Pest, All(FieldCheckRules.Pest, "CLEAR")));
        Assert.NotEmpty(FieldCheckRules.Problems(FieldCheckRules.Pest, All(FieldCheckRules.Pest, "GOOD")));
        Assert.NotEmpty(FieldCheckRules.Problems(FieldCheckRules.Pest, All(FieldCheckRules.Pest, FieldCheckRules.NotChecked)));
        Assert.NotEmpty(FieldCheckRules.Problems(FieldCheckRules.Pest, All(FieldCheckRules.Pest, "CLEAR").Skip(1).ToList()));
        Assert.NotEmpty(FieldCheckRules.Problems("OTHER", []));
    }

    [Fact]
    public void Findings_name_what_needs_attention_and_count_what_was_not_looked_at()
    {
        var id = Guid.NewGuid();
        var rows = new FieldCheckRows([new FieldCheckRow { PublicId = id, KindCode = FieldCheckRules.Water }],
            [new FieldCheckItemRow { CheckId = id, ItemCode = "TOILET", ConditionCode = "ACTIVE" }, new FieldCheckItemRow { CheckId = id, ItemCode = "SHOWER", ConditionCode = FieldCheckRules.NotChecked }]);

        Assert.Equal(["Toilet: Leaking", "1 not checked"], FieldCheckService.Describe(rows).Single().Findings);
    }
}
