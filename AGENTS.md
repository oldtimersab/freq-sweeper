# Agent instructions

## Project Structure

- Before adding, moving, or reorganizing files, consult
  `docs/project_structure.md`. It describes the intended structure, which may
  differ from the current checkout.
- Use it as the target when planning file changes; don't assume every listed
  folder or project already exists.
- Don't take files that are in a directory called Unused into account when making architectural decisions.

## Coding Style

- Follow the rules in `.editorconfig` in addition to these rules.

### C#

- Do not use primary constructors. Use conventional constructors.
- Records must use explicit properties with `required` and `init`.
  Do not use positional records.
- Service dependencies must be stored in private readonly fields.
- Omit explicit private accessibility modifiers when private
  is the default accessibility.
- Seal concrete classes and records unless inheritance is
  intentionally supported or required by a framework.
- Prefer interfaces for application service contracts.
- Order members by: fields, properties, constructors, methods.
- Then order by readonly, private, protected, public.

### Razor Components

- Directives order: @page, @rendermode, @using, @implements, @attribute, @inject
