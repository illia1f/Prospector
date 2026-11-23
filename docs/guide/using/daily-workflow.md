# Daily workflow

Agents find people and score them. I decide who joins my network, reach out myself and record how far I got.
The web viewer runs at the address [Getting started](getting-started.md#docker-or-local) lists for your mode.

## 1. Find people

In Claude Code or Codex, started in the repository:

```
/scout <who> --company <name>
```

For example `/scout engineering managers --company Monzo`. The agent shows the filters it will use, lists the people I
already know at that company, then fetches one page at a time, saves it and scores the new people.

| Option | Does |
|---|---|
| `--pages <n>` | Fetches that many pages without asking "next page?" after each |
| `--job <id>` | Links the prospects it finds to that job |
| `--rubric <name>` | Scores with `.agents/skills/scout/rubrics/<name>.md` instead of `default.md` |
| `--source <platform>` | Searches another platform than Clay ([Platforms](../developing/platforms.md)) |

- The same search run again continues where it stopped, in any session. A search with no pages left says so and
  suggests others to try.
- The rubric decides what a good match is, and what a search uses for a filter I leave out (its "Search defaults").
  Edit `.agents/skills/scout/rubrics/default.md` to change either.
- The rubric is personal, so git ignores it. Setup creates it from `default.example.md`, and `/scout` stops until
  every line marked `TODO(you)` is filled in. For another rubric, copy the template to `rubrics/<name>.md`.
- Agents never contact anyone, and can't accept anybody into my network.

The steps the agent follows are in `.agents/skills/scout/SKILL.md`.

## 2. Triage

The **Triage** page lists everyone waiting for a decision, best score first, with the reasons for the score.

| Button | What happens |
|---|---|
| Accept | They join my network and appear on the People page. The message that confirms it offers **Mark as request sent**, for when I sent the connection request straight away. |
| Reject | They are never shown again. |
| Snooze | They are hidden for a while; the button's tooltip says how long. |

Only this page turns a prospect into a person in my network
([why](../../adr/0008-agents-propose-i-decide.md)).

## 3. Reach out

I contact people myself, on the platform. The **People** page records how far I got with each of them:

Not contacted → Request sent → Connected → Messaged → Replied

- **Update** on a row sets any status, so a misclick can be undone and a step skipped.
- The chips under the search boxes filter by status and count the people at each.
- Under each status is how long ago it changed.

### Import connections from LinkedIn

Brings my LinkedIn connections into the People page in one go: everyone there who accepted my connection request
becomes Connected, instead of one **Update** per person, and connections who aren't there yet are added.

1. On LinkedIn, open **Settings → Data privacy → Get a copy of your data**, tick **Connections** and request the
   archive. LinkedIn emails a download link. Put the `Connections.csv` from that download under `imports/`, which
   git ignores.
2. On the People page, press **Import connections** and choose that file.
3. Check the preview: the people in my network who become Connected, the connections who will be added (marked
   New), and how many requests are still waiting. Nothing changes until I confirm.
4. Press the button under the preview. Everyone in it is now Connected, dated the day LinkedIn gives.

What it does and doesn't do:

- In my network, only people at Not contacted or Request sent move. Someone I already messaged stays where they
  are, so importing the same file twice changes nothing.
- A connection who isn't in my network is added with the name, job and company the file gives.
- A connection who is a prospect, waiting or rejected, is not added: the Triage page decides prospects. Once I
  accept them there, the next import marks them Connected.
- People are matched by their profile key, never by name. Someone in my network without a LinkedIn key (a search
  returned them with no LinkedIn link) is not recognised: they keep their status, count as still waiting, and the
  file's entry for them shows as New.
- Nothing is fetched from LinkedIn: the file is one I downloaded myself.
- Rows LinkedIn exports without a profile link are skipped, and a connection without a name is not added. The
  preview counts both.

## 4. Track applications

The **Applications** page tracks the jobs I am interested in.

- **Track a job** adds one: company, title, and optionally the posting's link and location. It starts as Saved.
- **Move to** on a row offers the statuses that may follow the current one. Moves only go forward, and a closed
  application stays closed. The rule is in `src/Prospector.Domain/JobApplications/JobApplicationStatusTransitions.cs`.
- The chips switch between all, active, saved and closed applications.

## Working while agents work

The viewer can stay open while an agent searches. **Refresh** on the Triage page brings in the prospects it has saved
since; so does any decision. When two places change the same thing (an agent scoring a prospect
I am deciding on, or two viewer tabs), the later change is refused with a message and the list reloads. More:
[Database schema](../developing/database-schema.md#running-both-apps-at-once).
