# Platforms

A **platform** is any outside service the system knows by name: Clay, LinkedIn, later GitHub or a job board.
Each has a short lowercase name such as `clay` (letters, digits and hyphens; `Domain/Platforms/PlatformId.cs`).

The core knows no platform by name. Everything specific to one platform lives in its **platform pack**, so adding a
platform means adding files, not editing the domain.

## Two roles

| Role | Meaning | Example |
|---|---|---|
| Source | Agents run searches there. It has its own filters, paging cursors and ids for the people it returns. | `clay` |
| Identity host | People have a profile there, and the profile's URL identifies them whichever source found them. | `linkedin` |

A platform can be both. Clay is a source that returns LinkedIn URLs, so it is a source and LinkedIn is the identity host.

The Prospector MCP server never calls a platform. Agents search a platform through that platform's own MCP server
and save what they find through the `prospector` tools, naming the platform in the `source` parameter.

## How a person gets a key

Every discovered person gets one key of the form `platform:id`. All "have I seen this person?" checks use it.

1. If the person's profile URL belongs to an identity host, the key comes from the URL:
   `https://www.linkedin.com/in/John-Doe-123/` becomes `linkedin:john-doe-123`.
2. Otherwise the key is the source's own id for the person: `clay:<id>`.
3. With neither, the page is refused with an error that says what is missing.

Because of rule 1, the same person found on two sources is one prospect, not two.
The rules live in `Application/Platforms/ProfileKeyResolver.cs`.

Searches are separate per source: the same filters on `clay` and on another source are two searches, each with its
own pages and cursor.

## What a platform pack contains

| Part | Needed when | Where |
|---|---|---|
| A skill, `platform-<name>` | always | `.agents/skills/platform-<name>/SKILL.md` |
| The platform's MCP server and the cost policy of its tools | the platform has an MCP server | `tools/Prospector.AgentSetup/Servers/ServerCatalog.cs` and `.agents/permissions.json` |
| A profile identifier | the platform is an identity host | `src/Prospector.Application/Platforms/<Name>/` |
| A name and icon for the web viewer | you want more than a plain link icon | `src/Prospector.Web/Theme/PlatformStyle.cs` |

A source that is not an identity host needs **no server code at all**.

## Adding a platform

1. **Write the skill.** Copy the shape of `.agents/skills/platform-clay/SKILL.md`. `/scout` refers to these sections by
   name, so keep the headings:

   | Section | Says |
   |---|---|
   | Source name (under the title) | the exact name to pass as `source` |
   | Hard rules | what agents must never do there, and what costs money |
   | Building a search | how a request becomes filters, and how the filters become the platform's search call |
   | Cursors | what the platform's cursor is and what to do when it expires |
   | People identity | which fields to send as `profileUrl` and `externalId` |
   | Tool reference | each tool's cost, paging and traps |

2. **Register its MCP server** in `ServerCatalog.cs`, and sort its tools into `allow` (free and safe) and `ask`
   (costs money or changes something) in `.agents/permissions.json`.
3. **Identity hosts only:** add a class implementing `IProfileIdentifier` in `Application/Platforms/<Name>/` and one
   registration line in `Application/DependencyInjection.cs`. `LinkedIn/LinkedInProfileIdentifier.cs` is the example.
   A source that is also an identity host must send profile URLs, so its keys come from this class.
4. **Run setup again** ([Setup](setup.md)), so the agents get the new server, tool approvals and skill.
5. Search it: `/scout <who> --company <name> --source <name>`.

## Deliberately missing

- **No list of allowed sources.** Any valid name starts a search, so a new source needs no code. The skill states the
  name once, which is what keeps it spelled the same way every time.
- **No connectors inside the server.** Fetching stays with the agents and the platforms' own MCP servers.
