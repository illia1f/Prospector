# Roadmap

Draft. Features I want to add, in the order I expect to build them. Nothing here exists yet unless it says so.
Items under "Now" are decided; everything under "Later" is a candidate and may change or be dropped.

What exists today: agents find **people** on Clay, save them as prospects and score them; I triage prospects in the
web viewer and mark how far I got in reaching out to each accepted person (request sent, connected, messaged,
replied), one by one or by importing the connections file LinkedIn exports, which also adds the people I am
already connected to ([Daily workflow](using/daily-workflow.md#import-connections-from-linkedin)); jobs and
applications are entered by hand in the web viewer. A new place to search people is added as a platform pack, without touching the core
([Platforms](developing/platforms.md)); Clay is the only pack so far.

## Now: job search

Agents find jobs the way they find people today.

- **Job leads.** A discovered job waits for triage like a prospect does: agents find and score it, I accept, reject or
  snooze it in the web viewer. An accepted lead becomes a job with an application to track.
- **Job search slices.** Searches get a kind (people, jobs), so job searches resume by page and cursor and are marked
  exhausted the same way people searches are.
- **Job identity.** A posting gets a stable key from its URL or the source's id, so the same posting found twice, or
  on two boards that link to the same page, is one lead.
- **A job-finding skill and rubric**, next to `/scout`, with its own scoring criteria (role fit, location, seniority,
  salary when stated).
- **Packs grow job sections.** A platform that lists jobs adds how to search them and how to identify a posting.
- **From job to people.** From an accepted job, start a people search for that company and role (`/scout --job`
  already links prospects to a job).

Open questions:

- Which job source first? It decides the filters, the paging and how postings are identified.
- Is the same role posted on two boards one lead or two? Matching by company and title is guesswork; matching by URL
  is exact but misses reposts.
- Does accepting a lead create the application straight away, or only the job?

## Later: candidates

### Company search

- Discover companies by industry, size, location, tech stack or open roles, and triage them as targets.
- Give companies a stable identity (their domain) instead of only a unique name, so `Monzo` and `Monzo Bank Ltd` are
  one company.
- A company page in the viewer: its jobs, the people I know there, prospects still waiting.

### Data sync

- **Job status refresh.** Recheck tracked postings and flag the ones that closed or changed.
- **People refresh.** Recheck accepted people for a new title or company, so the network stays current.
- **Enrichment on request.** Contact details for accepted people only, with the cost confirmed per call.
- **Scheduled runs.** Saved searches that rerun on a schedule and leave new leads in the triage queue.

### Outreach and follow-up

- Record on which channel I contacted someone (the outreach status and its dated history already exist).
- Follow-up reminders for unanswered messages and for applications that went quiet.
- Message drafts for a person and a job, which I send myself. Agents never send.

### Applications

- Interviews, with dates, linked to the application and to my calendar.
- Notes and documents per application (which CV, cover letter, prep notes).
- A simple funnel view: leads, applied, interviewing, offers, and where things stall.

### More identity

- Several profiles for one discovered person (LinkedIn and GitHub in the same result).
- Merging two people who turn out to be the same.

## Not planned

- The Prospector server calling platforms itself (connectors, background fetchers).
- Plugins loaded at runtime from separate assemblies.
- Automating LinkedIn, or sending messages and connection requests on my behalf.
