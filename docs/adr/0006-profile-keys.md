# 0006. People are identified by a `platform:id` key

Status: accepted
Date: 2026-11-21

## Context

The same person will turn up again and again: on the next page, in next week's search, on a different source. The
system has to know "I've seen this one" without guessing from names.

## Decision

Every discovered person gets one key of the form `platform:id`. If their profile URL belongs to a platform that
identifies people (LinkedIn today), the key comes from that URL. If not, it's the source's own id for them. With
neither, the page is refused.

The exact rules are in [Platforms](../guide/developing/platforms.md#how-a-person-gets-a-key).

## Why

- The URL goes first because it's the same whichever source found the person. Clay and some future source both
  return LinkedIn URLs, so the same person from both is one prospect, not two.
- One string is simple to store, index, compare and read in a database browser.
- The format has no list of allowed prefixes, so keys keep working as platforms get added.
  See [0005](0005-platforms-are-packs.md).
- Refusing a person with no id is better than inventing one. A made-up key would never match anything later, and I'd
  get duplicates I can't explain.

## What I turned down

- **Only the source's own id.** Simple, but the same person on two sources becomes two prospects.
- **Matching by name and company.** Guesswork. Two people called John Smith at the same company are not rare enough.
- **A random internal id with a table of aliases.** More flexible, and probably where this ends up if I ever need to
  merge people. Not needed yet.

## What it costs

- A person has exactly one key. Somebody with both a LinkedIn and a GitHub profile can't have the two linked yet.
- If a person changes their LinkedIn URL, they look like a new person.
- The key format is stored in the database, so changing it later means migrating data.
