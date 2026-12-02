# Create branch from the branch flyout

## Why

Creating a branch was the one common git step that still needed a terminal or the IDE. It should work the way it does in
an IDE: click a button, type the name, and you are on the new branch.

## Goals

- A `＋ New` button next to "Search branches…". Clicking it swaps that row for a name box, `Create` and `✕`.
- `Create` (or Enter) runs `git switch -c <name>`. The branch starts at the current HEAD and becomes the current branch.
- Esc or `✕` closes only the form. A second Esc closes the flyout as before.

## Non-goals

- Choosing a start point other than HEAD (no base-branch picker).
- Creating a branch without checking it out.
- Pushing the branch. The existing `Push` publishes it (`push -u origin <branch>`).
- Remote branches in the list.

## Decisions

- **Inline form in the flyout** (picked). A separate dialog was rejected because it closes the flyout and needs its own
  window. A "Create branch 'x'" row in search results was rejected because it is not the button-and-textfield flow the
  user asked for.
- Uncommitted changes move to the new branch with `switch -c` (IDE default).
- No confirmation and no hot restart advice while the app runs, because HEAD's commit does not change.
- Names are validated by git itself, so an invalid or existing name shows git's message inline. Names that are empty or
  start with `-` are refused before git runs, the same as `SwitchAsync`.
- The action runs through the existing git action path (one action at a time, inline result, status refresh). On
  success the branch list reloads and the form closes. On failure the form stays open with the typed name.
- Esc: `FlyoutHost` asks the active content first (`IHandlesEscape`), so an open form can take the key.
