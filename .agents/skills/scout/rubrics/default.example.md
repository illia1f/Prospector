# Default rubric

Scores 0–10. The evaluator ([../references/evaluator.md](../references/evaluator.md)) applies this literally, so be explicit.

Priority: engineers who do the work I want to do, at the company I want to join. They know the team, can refer me, and
answer a peer more readily than a manager or recruiter does.

## Target
The target company and target role come from the run's target context.
The **target field** is the engineering discipline named in the target role (role "Senior Backend Engineer" → backend),
plus every keyword listed under "My field". A title is **in field** when it contains the discipline or one of those keywords.

## My field
- Field keywords: TODO(you): technologies and specialisms, comma-separated. Example: Python, Django, data engineering

Match keywords case-insensitively and as whole words: "API" is not in "Capital".
If "Field keywords" is empty, use only the discipline from the target role.

## Where I want to work
A contact is worth most when they work in a country I want to work in.

- Target countries: TODO(you): in order of preference. Example: Spain, Portugal, Italy
- Preferred among them: TODO(you): the ones I want most. Example: Spain
- Other acceptable: TODO(you): a region or a list, or "none". Example: any other EU country

A record is in a country when its location names that country, a region of it, or a city in it ("Austin, Texas" → USA).

## Step 1: base score
Read the title. Take the **first** row that matches, top to bottom.

| Row | Title describes | `role_type` | Base |
|---|---|---|---|
| 1 | A hard exclude (see below) | `other` | 0 |
| 2 | Hands-on engineer, in field: engineer, developer, programmer, SDE, architect or tech lead whose title is in field | `team_engineer` | 9 |
| 3 | Manager of in-field engineers: engineering manager, team manager or "head of" whose title is in field | `hiring_manager` | 7 |
| 4 | Hands-on engineer, discipline not stated: "Software Engineer", "Developer", "SDE" and nothing more specific | `team_engineer` | 7 |
| 5 | Engineering manager, discipline not stated | `hiring_manager` | 6 |
| 6 | Hands-on engineer in another discipline (for a backend target: frontend, mobile, DevOps/SRE, data, ML, QA automation, embedded) | `other` | 5 |
| 7 | In-house technical recruiter, talent acquisition or sourcer | `recruiter` | 4 |
| 8 | Engineering leadership: director or VP of engineering, head of engineering, CTO | `leadership` | 4 |
| 9 | Technical but not engineering: product manager, designer, data analyst, manual QA, support or solutions engineer | `other` | 2 |
| 10 | Anything else | `other` | 1 |

A title missing from the record: `role_type` `other`, score 1, flag `missing:title`. Skip step 2.

## Step 2: adjustments
Apply every adjustment that matches, then clamp the result to 0–10. Row 1 gets no adjustments: it stays 0.

| Adjustment | When | Flag |
|---|---|---|
| +1 | Rows 2 and 4 only: title says senior, staff, principal or lead | |
| −1 | Any row: title says intern, trainee, junior, student or apprentice | |
| 0 | Any row: location is in a "Preferred among them" country | |
| −1 | Any row: location is in a "Target countries" country that is not preferred | |
| −2 | Any row: location is in an "Other acceptable" country | `location_secondary` |
| −4 | Any row: location is in any other country | `location_outside` |
| −2 | Any row: the record's company is not the target company | `company_mismatch` |
| 0 | Row 4 or 5 matched | `field_unclear` |

A location missing from the record, or one that names no country, region or city ("Remote", "EMEA"): −1,
flag `missing:location`.

## Hard excludes (score 0)
- Sales, marketing, business development, account management, customer success, partnerships.
- Agency or external recruiters: a recruiting title at a company that is not the target company.
- Titles that say the person has left or is not working: "former", "ex-", "retired", "open to work", "seeking".

## Reasons
Write `reasons` as the matched row and the adjustments applied, then the title words that decided it:
`row 2 +senior: "Senior Backend Engineer"`.

## Search defaults
For `/scout`, when a request leaves a filter out. Not scoring criteria: the evaluator skips this section.

- Location: all "Target countries", in the order listed, as the locations of one slice.
- After that slice is exhausted: one slice per target country.
