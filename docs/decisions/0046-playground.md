# 0046: The playground is a GitHub Codespace

Superseded by [0049](0049-no-playground.md).

## Context

People should be able to change a sample and see the result without installing anything. Compiling visitor-supplied
Razor on a server of ours is remote code execution. The gallery is hosted as static files on GitHub Pages
([0010](0010-static-preview.md)), and the project has no server, hosting budget or third-party account.

## Options

- **Compile and run in the browser with WebAssembly.** It could stay on GitHub Pages. But Emblazor's interactions are
  posts handled by ASP.NET Core's static SSR pipeline, which doesn't run in the browser, so we would have to imitate
  routing, named form handling and antiforgery there. Visitors would be trying the imitation, not the library. It also
  means shipping the compiler to every visitor and keeping it in step with the Razor compiler.
- **A sandboxed server.** Real behavior, but it needs hosting, payment, and someone to keep hostile code contained.
- **A `dotnet new` template.** Cheap and useful, but the visitor needs the .NET SDK, which is what the playground is
  meant to avoid. `SampleProject` already covers copying a starting app.
- **Try .NET.** It runs C# snippets, not Razor pages.
- **GitHub Codespaces.** The visitor gets an editor and a real server in their browser, from a configuration file in
  this repository.

## Decision

The playground is a Codespace. `.devcontainer/devcontainer.json` builds the gallery and runs it with `dotnet watch`, so
editing a demo's `.razor` or `.razor.cs` updates the running page. The gallery and the README link to
`codespaces.new`. There is no editor in the gallery itself.

Behind the Codespaces port forwarder the app sees its own `localhost` address, and components build links from the
current address. When the `CODESPACES` variable is set, the gallery therefore trusts `X-Forwarded-Host` and
`X-Forwarded-Proto` from the loopback proxy. Nothing changes anywhere else.

## Consequences

- Actions, validation and uploads behave as they do in an app, because it is one.
- Visitors need a GitHub account, and the time counts against their own Codespaces allowance. The project pays nothing.
- The first start takes a few minutes while the container is created and the gallery is built.
- The container runs the library from the repository's source, so it shows `main`, not the last published package.
