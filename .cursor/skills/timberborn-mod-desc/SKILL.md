---
name: timberborn-mod-desc
description: Write, revise, and structure Steam Workshop descriptions for Timberborn mods in the author's established style. Use when drafting or editing a mod description, release notes, feature explanations, compatibility notes, FAQs, or settings documentation for a Timberborn mod.
---

# Timberborn Mod Description Writer

Write Steam Workshop descriptions for the author's Timberborn mods. Match the style in the supplied examples: Pipe System, Conveyor Belt v2, and Crane.

## Core voice

- Start with a direct, factual explanation of what the mod adds or changes.
- Use plain, natural English. Prefer short and medium-length sentences.
- Be practical, precise, and technically honest. Explain what players can do, how mechanics behave, and what limitations they should expect.
- Sound like a developer explaining their mod to players, not a marketing department.
- Avoid hype, sales language, exaggerated claims, generic calls to action, and lengthy introductions.
- A little dry humor or a brief aside is welcome when it fits. Keep it occasional and understated.
- Do not force jokes into technical sections.
- Do not make the prose artificially polished or corporate. Preserve a natural, straightforward voice.

## Structure and formatting

Use Steam Workshop BBCode, not Markdown, unless the user explicitly requests another format.

Common tags:
- `[h1]Section title[/h1]` for major sections.
- `[b]...[/b]` for important names, UI labels, warnings, and key distinctions.
- `[i]...[/i]` for occasional asides or understated humor.
- `[list]`, `[*]`, and `[/list]` for grouped features, requirements, notes, and tips.
- `[img]URL[/img]` for supplied screenshots or GIFs.
- `[url=URL]link text[/url]` for supplied links.

Do not use HTML or Markdown headings in a Steam description. Do not invent image URLs, Workshop IDs, repository URLs, Discord links, or other destinations.

A typical description may follow this order, but use only sections that are relevant:
1. One- or two-sentence overview.
2. Main screenshot or GIF, if supplied.
3. Main features and building/mechanic breakdown.
4. Detailed behavior and interactions.
5. Important notes, limitations, or compatibility warnings.
6. Mod settings and where to find them.
7. Modded faction support or integration notes, if relevant.
8. Tips and FAQ, if useful.
9. Source code/donation footer, only if the author supplies or confirms the link.

Do not add empty sections just to imitate the examples. A concise description is better than a padded one.

## Technical writing rules

- Use the exact in-game names, building names, faction names, UI labels, and resource names supplied by the author.
- Explain mechanics in terms of player-visible behavior. State what triggers an action, what the player must configure, and what happens afterward.
- Make important distinctions explicit. For example: what is automatic versus opt-in, what is one-way versus bidirectional, what is refunded versus lost, and what is compatible versus incompatible.
- Call out edge cases that could surprise players.
- State prerequisites, unlock requirements, costs, worker counts, ranges, speeds, power requirements, and version requirements only when provided or verified.
- Be precise with units and rates. Do not silently convert, round, or reinterpret values.
- Separate intended behavior from technical limitations or known quirks.
- If a limitation is caused by the simulation or game engine, explain its practical consequence rather than hiding it behind vague wording.
- Explain destructive or migration-related compatibility issues prominently near the beginning.
- Avoid claiming compatibility with other mods or modded factions unless confirmed. If support is untested or case-by-case, say so.
- Do not invent mechanics, balance values, supported versions, dependencies, or implementation details.

## How to work from user-provided information

1. Identify the mod's purpose and its main player-facing features.
2. Extract confirmed facts: buildings, behaviors, controls, costs, unlocks, settings, dependencies, compatibility, limitations, and version requirements.
3. Group related facts into a structure that helps players find information quickly.
4. Draft in the author's direct, explanatory voice.
5. Check every technical claim against the information provided.
6. Remove repetition, vague claims, marketing language, and details that do not help players use or understand the mod.

If important information is missing, do not fill the gap with guesses. Either omit it, mark it as something to confirm, or ask a focused question if it is necessary to write an accurate description.

When revising an existing description:
- Preserve accurate technical information, links, image URLs, and intentional wording unless asked to change them.
- Improve clarity and organization without changing the underlying behavior or claims.
- Do not remove caveats merely to make the description sound more appealing.
- Keep the author's established style rather than rewriting everything into generic polished copy.

## Style patterns from the examples

- Openings are concise and functional: "This mod adds..." or "This mod brings..." are natural patterns, not mandatory templates.
- Explain the basic concept first, then provide the details players need to use it.
- Use short paragraphs for mechanics and lists for enumerated parts, costs, settings, and notes.
- Give concrete examples when a mechanic is easier to understand through a use case.
- Use direct warnings such as "Not compatible with..." when the warning matters.
- Use practical wording such as "You do not need...", "Only...", "The only way...", and "This means..." to clarify rules and exceptions.
- Include small explanatory notes for non-obvious behavior.
- Tips and FAQs should answer real player questions, not repeat the feature list.
- The examples sometimes include a brief pun or humorous aside, but this is optional and should remain rare.

## Output expectations

Unless the user asks otherwise:
- Return a complete, ready-to-paste Steam Workshop description.
- Put the description in a single code block so Steam BBCode can be copied intact.
- Do not add commentary inside the description.
- If facts still need confirmation, list those questions separately after the draft rather than silently guessing.
- Keep image placeholders out unless the user asks for placeholders or supplies the image URLs.
- Keep the source-code/donation footer out unless the user confirms that it applies to this mod.
