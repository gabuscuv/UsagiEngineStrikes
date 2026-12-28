# Dialogue and Script Grammar (Stage 2, KI-07)

**Status:** Implemented for the headless validation gate on 2026-12-28. See `tests/CharacterizationTests/DialogueTests.cs` and [testing.md](testing.md).

## 1. Segments and typewriter

- Dialogue text is split on `;` into ordered segments. Empty and trailing segments are preserved.
- After the initial delay update, a segment types one visible text unit per timed update while `acom[0] > 0.01s`.
- Text positions use `int` (`segmentPosition`), never bytes. A UTF-16 surrogate pair is treated as one visible text unit, so Unicode text is not split mid-code-point.
- Auto-wrap preserves the legacy threshold: after 20 visible units, if the next visible character is a space, a newline is appended and the wrap counter resets. The source position is tracked independently from `textonScreen.Length`, so an inserted newline can no longer make a segment complete early or index past the end.
- A segment is complete when both the source segment and any command-produced text have been fully consumed.

## 2. Completion and skipping

- `Z` clears the screen and advances only when the current segment is complete; it is ignored while the typewriter is still working.
- Empty and command-only segments are complete immediately but still wait for `Z`, matching the existing empty-segment behaviour.
- On the last segment, `Z` returns `true` (dialogue complete).
- `Enter` returns `true` immediately, skipping the entire dialogue without running remaining commands. It reads the `KeyboardState` passed to `Dialog.Update`, not the static `Keyboard.Current`.
- Repeated `Z`/`Enter` input after completion is safe and remains complete.

## 3. Script commands

Commands are inline tokens in segment text. A token starts with `_us_` and ends at the first underscore followed by end-of-segment or a non-alphanumeric character; internal underscores are allowed when followed by an ASCII letter or digit. The handler name is the token without its trailing underscore, e.g. `_us_kbr_en_` → `_us_kbr_en`.

- Recognized commands: `_us_kbr_en`, `_us_kbr_dis`, `_us_get_user`, `_us_get_files`, `_us_beep`, `_us_beep2`.
- Commands execute when the typewriter reaches them; parsing does not mutate segment indices or source text.
- `_us_get_user` and `_us_get_files` return text that is queued as pending typewriter output and typed on subsequent updates.
- Well-formed unknown commands are consumed and produce no output; they wait for `Z` if the segment has no other text.
- Unterminated or malformed `_us_` sequences are treated as literal visible text rather than executed. Ordinary underscores (for example `hello_world_again`) are always literal text.
- Both repository map texts remain compatibility fixtures and run their embedded `_us_kbr_en_` / `_us_beep2_` commands.

## 4. Key files

- `4thof4th/1_Class/DialogueParser.cs` — bounds-safe tokenizer/text-unit reader.
- `4thof4th/1_Class/5_Dialog.cs` — dialogue state, typewriter, command dispatch and owned-texture disposal.
- `tests/CharacterizationTests/DialogueTests.cs` — 18 deterministic tests covering the matrix above.
