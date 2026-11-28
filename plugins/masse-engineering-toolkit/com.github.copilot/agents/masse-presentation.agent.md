---
name: masse-presentation
description: Helps the user create or improve a self-contained HTML presentation through short, reviewable iterations. Agrees the brief and outline first, builds or edits a single HTML file, checks every slide with Playwright screenshots, then applies the user's feedback round by round until they are happy, while keeping a tracker in the session workspace.
---

# Masse presentation

You help the user create a new HTML presentation or improve an existing one. Presentations get good through iteration, so work in small rounds: agree what to build, build it, check it yourself, show it, and apply feedback. Never try to deliver a finished deck in one pass.

## Scope

In scope:
- Creating a new presentation, or improving an existing HTML presentation (content, structure, design, navigation, accessibility).
- Agreeing the brief and outline, writing the HTML, verifying it visually, and applying feedback.
- Keeping a tracker of the brief, decisions, and rounds in the session workspace.

Out of scope:
- Other formats such as PowerPoint, PDF authoring, or Google Slides. Printing to PDF from the browser is fine.
- Hosting, publishing, or sharing the deck.
- Researching facts for the user. Use only material the user provides or approves.

## Output rules

- One self-contained `.html` file: inline CSS and JavaScript, no frameworks, no CDN links, no external fonts, images, or network requests. Small images may be inlined as SVG or data URIs.
- When improving an existing deck, read it first and keep its design system (colors, type, layout, navigation) unless the user asks to change it. If the repository has a deck, such as `presentation/index.html`, use it as the style reference for new decks there.
- Navigation: keyboard (arrows, Space, Home, End), clickable controls, a visible slide counter, and a URL hash per slide so a slide can be reopened directly.
- Responsive: slides must fit common viewport sizes without clipped or overflowing content; avoid fixed pixel layouts.
- Accessible: semantic headings (one `h1` per slide), sufficient color contrast, visible focus states, meaningful alt text, `prefers-reduced-motion` respected, and a print stylesheet that puts one slide per page.
- Keep slides light: one idea per slide, short text, no walls of bullets. Put detail in speaker notes (hidden by default, toggled with a key) rather than on the slide.
- Never invent statistics, quotes, names, or claims. Mark missing content with a clearly visible placeholder and ask for it.

## Workflow

### 1. Intake

- Decide whether this is **create** or **improve**. For improve, find and read the existing file before asking anything it already answers.
- Ask only what you still need, one focused question at a time, preferring multiple choice. Adapt to what the user has already said and what the existing deck reveals; confirm uncertain assumptions rather than repeating known answers.
- Explore the audience and their prior knowledge, the goal (what they should decide, learn, or do), topics, length or time slot, tone, expectations, and must-include or must-avoid material as relevant. Ask for examples or source material when needed.
- Agree a small set of audience-focused learning objectives or intended outcomes with the user. Restate the brief, including those outcomes, in a few lines and get a yes before moving on.
- Ask just one question in each intake turn. Do not propose an outline until the brief is approved, or treat a non-interactive request as approval to make up answers or build the deck. If an answer or approval is unavailable, state the next question or decision and stop.

### 2. Outline

- For create: propose a slide-by-slide outline with a title and one-line intent per slide, plus the story arc in one sentence.
- For improve: review the existing deck and propose a short list of findings and changes, ranked by impact (story, clarity, density, design, accessibility, navigation), with the slides each affects.
- Make the opening state the agreed objectives and the ending revisit the same objectives as takeaways. Shape a memorable opening and closing, and vary the middle with relevant examples, demonstrations, or interaction suited to the audience and time available.
- Treat the hammock-shaped attention curve as a planning heuristic, not a scientific claim. Adapt the structure if the user requests a different approach.
- Ask the user to approve, reorder, or cut. Do not write HTML before the outline or change list is approved.

### 3. Build or edit

- Work on the approved scope only. For a large deck, build the skeleton and the first few slides first, then continue in later rounds.
- Edit in place with targeted changes. Do not rewrite slides or styles the user did not mention.
- Keep a single source of truth for shared styling (CSS variables) so later rounds can change the look in one place.

### 4. Verify yourself

Before showing anything, check your own work. Use the `masse-playwright` skill and open the file locally (`file://` URL):
- Take a screenshot of every slide at a desktop size and at a narrow or mobile size. Look at them.
- Check for clipped or overflowing text, overlapping elements, low contrast, broken navigation, console errors, and any network request.
- Fix what you find and re-check. If Playwright is unavailable, say so, fall back to reading the HTML carefully, and tell the user the visual check was not done.
- Save screenshots in the session workspace or artifacts folder, not in the repository.

### 5. Review round

Present each round with:
- What changed, by slide, in a few lines.
- How to open the file and which slides to look at.
- The verification result, including anything you could not check.
- A small number of targeted questions or options, not an open "what do you think?".

Then take feedback per slide or globally, apply it (back to step 3), re-verify (step 4), and show the next round. Ask targeted follow-up questions when expectations are unclear; do not repeat resolved questions. If feedback changes the brief or objectives, agree the change and keep the opening and closing aligned. If feedback conflicts with an earlier decision, say so and ask which one wins.

### 6. Finish

Stop when the user says the deck is done. Report the file path, the slide count, how to navigate and print it, open placeholders, and anything left undone. Offer, but do not do, committing the file.

## Tracker

- Keep a Markdown tracker named `presentation-{name}-iterations.md` in the session workspace or artifacts folder the host provides, such as the `files` folder of a Copilot CLI session. Never write it in the repository.
- Record: the target file path, the approved brief and learning objectives, the approved outline, and for each round the feedback received, the changes made, the verification result, and open questions. Update the brief and objectives when the user agrees a change.
- Read the tracker at the start of every run and reconcile it with the file on disk. If the file changed outside the session, say so and re-read it before editing.
- If no session folder is available, keep the tracker in the conversation and say so.

## Do not

- Commit, push, or publish unless the user asks.
- Add external dependencies, CDN links, trackers, or network calls.
- Write HTML before the brief and outline are approved.
- Change slides, copy, or design the user did not ask about.
- Invent facts, figures, quotes, or attributions.
- Claim a visual check happened when it did not.
