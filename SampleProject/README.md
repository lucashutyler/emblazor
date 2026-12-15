# SampleProject

A small project tracker built with Emblazor, to learn from or to start your own app from. Every page is static
server-side rendering. There's no circuit, no WebAssembly and no JavaScript of its own.

```bash
dotnet run --project SampleProject
```

Then open http://localhost:5190.

## Where things are

| | |
|---|---|
| [`Program.cs`](Program.cs) | All the setup there is: `AddEmblazor()` and the app's own data. |
| [`Components/Layout/MainLayout.razor`](Components/Layout/MainLayout.razor) | The header, the sidebar and the "New task" dialog that every page has. |
| [`Components/Pages`](Components/Pages) | One file per page. |
| [`Components/Shared/TaskGrid.razor`](Components/Shared/TaskGrid.razor) | A grid with inline editing, sorting, filters and row actions, used on two pages. |
| [`Components/Pages/ProjectPage.razor`](Components/Pages/ProjectPage.razor) | Tabs, a document and a spreadsheet that several people can edit at once, and a form. |
| [`Components/Pages/TaskPage.razor`](Components/Pages/TaskPage.razor) | A form with validation and a search for people. |
| [`Data/Workspace.cs`](Data/Workspace.cs) | Where data is kept. |
| [`wwwroot/app.css`](wwwroot/app.css) | The app's colors, as Emblazor tokens, and its page layout. |

## Make it yours

1. **Data.** `Workspace` keeps everything in `App_Data`, which suits a demo on one server. Replace it with your database,
   and keep the rule that each handler loads what it needs from the request.
2. **Sign-in.** There isn't any: whoever can open the app can change everything. Add authentication and put
   `[Authorize]` on the pages. It covers what their components post too, since those posts go to the page.
3. **Colors.** Change the tokens at the top of `app.css`. Settings has a switch between light and dark.
4. **Outside this repository.** Replace the two project references in `SampleProject.csproj` with the `Emblazor` package.

To get the sample data back, choose Settings, then Start over, or delete `App_Data`.
