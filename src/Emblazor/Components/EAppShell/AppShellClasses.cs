namespace Emblazor;

/// <summary>
/// Slots of <see cref="EAppShell"/>. The sidebar is a <c>&lt;dialog&gt;</c>: beside the content on wide screens, and
/// a modal drawer (matching <c>:modal</c> and <c>[open]</c>) on narrow ones. Layout, the breakpoint and the
/// sidebar's padding and size are structural, so <see cref="Sidebar"/> shouldn't set padding or margins.
/// </summary>
public sealed record AppShellClasses
{
    public string? Root { get; init; }

    /// <summary>The skip link. It's visually hidden until it has focus.</summary>
    public string? SkipLink { get; init; }

    public string? Header { get; init; }

    /// <summary>The button that opens the drawer. Hidden on wide screens.</summary>
    public string? SidebarTrigger { get; init; }

    public string? HeaderContent { get; init; }

    /// <summary>The row holding the sidebar and the content column.</summary>
    public string? Body { get; init; }

    public string? Sidebar { get; init; }

    public string? SidebarContent { get; init; }

    /// <summary>The drawer's close button. Shown only while the drawer is open.</summary>
    public string? SidebarClose { get; init; }

    /// <summary>The column holding main and the footer.</summary>
    public string? Content { get; init; }

    public string? Main { get; init; }

    public string? Footer { get; init; }

    internal static readonly AppShellClasses Default = new()
    {
        Root = "e-app-shell",
        SkipLink = "e-app-shell__skip-link",
        Header = "e-app-shell__header",
        SidebarTrigger = "e-app-shell__menu-button",
        HeaderContent = "e-app-shell__header-content",
        Body = "e-app-shell__body",
        Sidebar = "e-app-shell__sidebar",
        SidebarContent = "e-app-shell__sidebar-content",
        SidebarClose = "e-app-shell__close",
        Content = "e-app-shell__content",
        Main = "e-app-shell__main",
        Footer = "e-app-shell__footer",
    };

    internal static readonly AppShellClasses Bootstrap = new()
    {
        Root = "e-bs-app-shell bg-body text-body",
        SkipLink = "btn btn-primary m-2 shadow",
        Header = "navbar flex-nowrap gap-2 border-bottom bg-body px-3",
        SidebarTrigger = "btn btn-link link-body-emphasis p-1 lh-1",
        HeaderContent = "d-flex flex-grow-1 align-items-center justify-content-between gap-3",
        Body = "",
        Sidebar = "e-bs-app-shell__sidebar border-0 border-end bg-body text-body",
        SidebarContent = "d-flex flex-column gap-2 p-3",
        SidebarClose = "btn-close align-self-end",
        Content = "",
        Main = "px-3 py-4 px-lg-5",
        Footer = "border-top px-3 py-3 small text-body-secondary px-lg-5",
    };

    internal static readonly AppShellClasses Tailwind = new()
    {
        Root = "bg-white text-zinc-900 antialiased dark:bg-zinc-950 dark:text-zinc-100",
        SkipLink = "m-2 rounded-md bg-blue-600 px-3 py-2 text-sm font-medium text-white shadow-lg focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-600",
        Header = "flex min-h-14 items-center gap-3 border-b border-zinc-200 bg-white/90 px-4 backdrop-blur dark:border-zinc-800 dark:bg-zinc-950/90",
        SidebarTrigger = "-ms-1.5 inline-flex size-9 cursor-pointer items-center justify-center rounded-md text-zinc-700 hover:bg-zinc-100 focus-visible:outline-2 focus-visible:outline-blue-600 dark:text-zinc-300 dark:hover:bg-zinc-800",
        HeaderContent = "flex min-w-0 flex-1 items-center justify-between gap-4",
        Body = "",
        Sidebar = "border-e border-zinc-200 bg-white text-zinc-900 transition-transform duration-200 ease-out backdrop:bg-black/50 open:shadow-xl starting:open:-translate-x-full rtl:starting:open:translate-x-full dark:border-zinc-800 dark:bg-zinc-950 dark:text-zinc-100",
        SidebarContent = "flex flex-col gap-2 p-3",
        SidebarClose = "inline-flex size-8 shrink-0 cursor-pointer items-center justify-center self-end rounded-md text-zinc-500 hover:bg-zinc-100 hover:text-zinc-900 focus-visible:outline-2 focus-visible:outline-blue-600 dark:hover:bg-zinc-800 dark:hover:text-zinc-100",
        Content = "",
        Main = "px-4 py-6 sm:px-6 lg:px-10 lg:py-8",
        Footer = "border-t border-zinc-200 px-4 py-4 text-sm text-zinc-500 sm:px-6 lg:px-10 dark:border-zinc-800 dark:text-zinc-400",
    };

    internal static readonly AppShellClasses Shadcn = new()
    {
        Root = "bg-background text-foreground",
        SkipLink = "m-2 rounded-md bg-primary px-3 py-2 text-sm font-medium text-primary-foreground shadow-md focus-visible:outline-hidden focus-visible:ring-[3px] focus-visible:ring-ring/50",
        Header = "flex min-h-14 items-center gap-2 border-b bg-background/95 px-4 backdrop-blur supports-[backdrop-filter]:bg-background/60",
        SidebarTrigger = "-ms-1 inline-flex size-8 cursor-pointer items-center justify-center rounded-md focus-visible:outline-hidden hover:bg-accent hover:text-accent-foreground focus-visible:ring-[3px] focus-visible:ring-ring/50 [&_svg]:size-4",
        HeaderContent = "flex min-w-0 flex-1 items-center justify-between gap-4",
        Body = "",
        Sidebar = "border-e bg-background text-foreground transition-transform duration-200 ease-in-out backdrop:bg-black/50 open:shadow-lg starting:open:-translate-x-full rtl:starting:open:translate-x-full",
        SidebarContent = "flex flex-col gap-2 p-2",
        SidebarClose = "inline-flex size-7 shrink-0 cursor-pointer items-center justify-center self-end rounded-xs opacity-70 focus-visible:outline-hidden transition-opacity hover:opacity-100 focus-visible:ring-[3px] focus-visible:ring-ring/50",
        Content = "",
        Main = "p-4 md:p-6 lg:p-8",
        Footer = "border-t px-4 py-4 text-sm text-muted-foreground md:px-6 lg:px-8",
    };
}

public partial record EmblazorTheme
{
    public AppShellClasses AppShell { get; init; } = new();
}
