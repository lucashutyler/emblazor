using Microsoft.AspNetCore.Components;

namespace KindlingUI.Tests;

public sealed class StepperTests : KindlingTestContext
{
    private IRenderedComponent<KStepper> RenderWizard(string url, bool linear = false, string? finishHref = null, string? lastForm = null)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(url);
        return Render<KStepper>(p => p
            .Add(s => s.Name, "wizard")
            .Add(s => s.Linear, linear)
            .Add(s => s.FinishHref, finishHref)
            .AddChildContent<KStep>(s => s.Add(x => x.Title, "Account").Add(x => x.Name, "account").AddChildContent("<p>Account step</p>"))
            .AddChildContent<KStep>(s => s.Add(x => x.Title, "Profile").Add(x => x.Description, "About you").AddChildContent("<p>Profile step</p>"))
            .AddChildContent<KStep>(s => s.Add(x => x.Title, "Done").Add(x => x.Name, "done").Add(x => x.Form, lastForm).AddChildContent("<p>Done step</p>")));
    }

    private static string[] States(IRenderedComponent<KStepper> stepper) =>
        stepper.FindAll("ol > li").Select(li => li.GetAttribute("data-state")!).ToArray();

    [Fact]
    public void Without_a_step_in_the_url_the_first_step_is_current()
    {
        var stepper = RenderWizard("/signup");

        Assert.Equal(["current", "upcoming", "upcoming"], States(stepper));
        Assert.Equal("step", stepper.Find("ol > li:first-child [aria-current]").GetAttribute("aria-current"));
        Assert.Equal("Account step", stepper.Find("[data-k-step-panel]").TextContent.Trim());
        Assert.Empty(stepper.FindAll("[data-k-step-back]"));
        Assert.EndsWith("/signup?wizard.step=2", stepper.Find("a[data-k-step-next]").GetAttribute("href"));
        Assert.Contains("Step 1 of 3", stepper.Markup);
    }

    [Fact]
    public void The_step_in_the_url_decides_the_current_step()
    {
        var stepper = RenderWizard("/signup?wizard.step=2&plan=pro");

        Assert.Equal(["complete", "current", "upcoming"], States(stepper));
        Assert.Equal("Profile step", stepper.Find("[data-k-step-panel]").TextContent.Trim());
        Assert.Equal("Profile", stepper.Find("[aria-current=step] [id]").TextContent);
        Assert.Equal(stepper.Find("[aria-current=step] [id]").Id, stepper.Find("[data-k-step-panel]").GetAttribute("aria-labelledby"));
        Assert.Equal("http://localhost/signup?plan=pro", stepper.Find("a[data-k-step-back]").GetAttribute("href"));
        Assert.EndsWith("?wizard.step=done&plan=pro", stepper.Find("a[data-k-step-next]").GetAttribute("href"));
        Assert.Contains("(completed)", stepper.Find("ol > li:first-child").TextContent);
        Assert.Contains("Step 2 of 3", stepper.Markup);
    }

    [Fact]
    public void Step_names_match_case_insensitively()
    {
        Assert.Equal(["complete", "complete", "current"], States(RenderWizard("/signup?wizard.step=DONE")));
    }

    [Fact]
    public void An_unknown_step_falls_back_to_the_first()
    {
        Assert.Equal(["current", "upcoming", "upcoming"], States(RenderWizard("/signup?wizard.step=nope")));
    }

    [Fact]
    public void Linear_steppers_link_only_to_earlier_steps()
    {
        var stepper = RenderWizard("/signup?wizard.step=2", linear: true);

        Assert.NotNull(stepper.Find("ol > li:nth-child(1) a"));
        Assert.Empty(stepper.FindAll("ol > li:nth-child(3) a"));
    }

    [Fact]
    public void Free_steppers_link_to_every_other_step()
    {
        var stepper = RenderWizard("/signup?wizard.step=2");

        Assert.NotNull(stepper.Find("ol > li:nth-child(1) a"));
        Assert.Empty(stepper.FindAll("ol > li:nth-child(2) a"));
        Assert.EndsWith("?wizard.step=done", stepper.Find("ol > li:nth-child(3) a").GetAttribute("href"));
    }

    [Fact]
    public void The_last_step_has_no_Finish_without_FinishHref_or_a_form()
    {
        Assert.Empty(RenderWizard("/signup?wizard.step=done").FindAll("[data-k-step-next]"));
    }

    [Fact]
    public void Finish_links_to_FinishHref()
    {
        var finish = RenderWizard("/signup?wizard.step=done", finishHref: "/welcome").Find("a[data-k-step-next]");

        Assert.Equal("/welcome", finish.GetAttribute("href"));
        Assert.Equal("Finish", finish.TextContent);
    }

    [Fact]
    public void Next_submits_the_form_of_a_step_with_one()
    {
        var button = RenderWizard("/signup?wizard.step=done", lastForm: "confirm").Find("button[data-k-step-next]");

        Assert.Equal("submit", button.GetAttribute("type"));
        Assert.Equal("kform-confirm-form", button.GetAttribute("form"));
        Assert.Equal("Finish", button.TextContent);
    }

    [Fact]
    public void Steps_need_unique_names()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Render<KStepper>(p => p
            .AddChildContent<KStep>(s => s.Add(x => x.Title, "One").Add(x => x.Name, "same"))
            .AddChildContent<KStep>(s => s.Add(x => x.Title, "Two").Add(x => x.Name, "Same"))));

        Assert.Contains("same", error.Message, StringComparison.OrdinalIgnoreCase);
    }
}
