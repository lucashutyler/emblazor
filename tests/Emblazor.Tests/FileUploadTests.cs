using Emblazor.Tests.Fixtures;
using Microsoft.AspNetCore.Http;

namespace Emblazor.Tests;

public sealed class FileUploadTests : EmblazorTestContext
{
    [Fact]
    public void Inside_a_form_it_is_a_native_file_input_that_posts_with_the_form()
    {
        var rendered = Render<PickerForm>();

        var input = rendered.Find("input[name='Model.Contract']");
        Assert.Equal("file", input.GetAttribute("type"));
        Assert.Equal(".pdf", input.GetAttribute("accept"));
        Assert.True(input.HasAttribute("required"));
        Assert.Null(input.GetAttribute("form"));
        Assert.False(input.HasAttribute("multiple"));
        Assert.Equal("Signed contract", rendered.Find($"label[for='{input.Id}']").TextContent.Replace("*", "").Trim());
        Assert.Single(rendered.FindAll("form"));
    }

    [Fact]
    public void Limits_are_rendered_for_the_browser_to_check_before_posting()
    {
        var rendered = Render<PickerForm>();

        var roots = rendered.FindAll("[data-e=file-upload]");
        Assert.Equal("2048", roots[0].GetAttribute("data-e-max-size"));
        Assert.Equal("1", roots[0].GetAttribute("data-e-max-files"));
        Assert.Equal("4", roots[1].GetAttribute("data-e-max-files"));
        Assert.True(roots[1].QuerySelector("input[type=file]")!.HasAttribute("multiple"));
    }

    [Fact]
    public void Script_only_parts_start_hidden()
    {
        var rendered = Render<EFileUpload<IFormFile>>(p => p.Add(u => u.Name, "avatar"));

        Assert.True(rendered.Find("[data-e-prompt]").HasAttribute("hidden"));
        Assert.True(rendered.Find("[data-e-files]").HasAttribute("hidden"));
        Assert.True(rendered.Find("progress[data-e-progress]").HasAttribute("hidden"));
        Assert.Contains("""<template data-e-file-item>""", rendered.Markup);
        Assert.Empty(rendered.FindAll("noscript"));
    }

    [Fact]
    public void The_prompt_asks_for_one_file_unless_several_are_allowed()
    {
        var one = Render<EFileUpload<IFormFile>>(p => p.Add(u => u.Name, "avatar"));
        var several = Render<EFileUpload<IReadOnlyList<IFormFile>>>(p => p.Add(u => u.Name, "docs").Add(u => u.Multiple, true));

        Assert.Equal("Choose a file or drop it here", one.Find("[data-e-prompt]").TextContent.Trim());
        Assert.Equal("Choose files or drop them here", several.Find("[data-e-prompt]").TextContent.Trim());
    }

    [Fact]
    public void Standalone_with_OnUpload_it_posts_through_its_own_multipart_action()
    {
        var rendered = Render<EFileUpload<IReadOnlyList<IFormFile>>>(p => p
            .Add(u => u.Name, "docs")
            .Add(u => u.Multiple, true)
            .Add(u => u.OnUpload, (FileUpload _) => { }));

        Assert.NotNull(rendered.Find("form#efileupload-docs-form[method=post]"));
        Assert.Equal("efileupload-docs-form", rendered.Find("input[type=file]").GetAttribute("form"));
        Assert.Equal("efileupload-docs-form", rendered.Find("[data-e=file-upload]").GetAttribute("data-e-action-form"));
        Assert.Contains("""<button type="submit" form="efileupload-docs-form" formenctype="multipart/form-data" """, rendered.Markup);
    }

    [Fact]
    public void The_value_type_must_be_a_file_or_a_list_of_files()
    {
        Assert.Throws<InvalidOperationException>(() => Render<EFileUpload<string>>(p => p.Add(u => u.Name, "file")));
        Assert.Throws<InvalidOperationException>(() => Render<EFileUpload<IFormFile>>(p => p.Add(u => u.Name, "file").Add(u => u.Multiple, true)));
    }

    [Fact]
    public void OnUpload_needs_a_name_and_isnt_for_fields_bound_by_OnChange()
    {
        Assert.Throws<InvalidOperationException>(() => Render<EFileUpload<IFormFile>>(p => p.Add(u => u.OnUpload, (FileUpload _) => { })));
        Assert.Throws<InvalidOperationException>(() => Render<EFileUpload<IFormFile>>(p => p
            .Add(u => u.Name, "file")
            .Add(u => u.OnChange, (ValueChange<IFormFile> _) => { })));
    }

    [Fact]
    public void Theme_slots_reach_every_part()
    {
        using var context = new EmblazorTestContext(EmblazorThemes.Bootstrap);

        var rendered = context.Render<EFileUpload<IFormFile>>(p => p
            .Add(u => u.Name, "avatar")
            .Add(u => u.Classes, new FileUploadClasses { DropZone = "my-3" }));

        Assert.Equal(["e-bs-dropzone", "rounded-3", "p-3", "text-center", "my-3"], rendered.Find("[data-e-dropzone]").ClassList);
        Assert.Contains("form-control", rendered.Find("input[type=file]").ClassList);
        Assert.Contains("e-bs-progress", rendered.Find("progress").ClassList);
        Assert.Contains("""<button type="button" class="btn-close" data-e-remove>""", rendered.Markup);
    }
}
