# Arka and Citra: story and world guideline

For anyone who writes, models or codes for the game, human or AI. [LORE.md](LORE.md) holds the facts and their status. **Full spoilers.**

The rules below are a first draft for the owner's review. The knowledge rule (section 4) follows from Decided lore; the rest can change on the owner's word.

## 1. Before you start

1. Read LORE.md. Build only what is marked **Decided**, and only when a task asks for it.
2. If your work needs something **Proposed** or **Open**, ask the owner. Do not settle it in code, a sign or a line of dialogue.
3. When the owner decides something, change its status in LORE.md in the same commit.

## 2. The core

> **Every victory of yours is paid for by your neighbours.**

This is the proposed core of the game. A feature that does not serve it can wait.

| Question to ask of a scene or feature | Good sign |
| --- | --- |
| Who pays for this? | A neighbour the player can name |
| What does the player learn? | Something the regime would rather hide |
| What is funny, and why does it hurt? | The joke comes from the system, not from the poor |
| Can it be undone? | No, and the player sees the result |

### The form of the game

An **adventure RPG in the manner of Telltale's games**: full dialogue, cinematic scenes, multiple choices and consequences. The owner decided this on 30 December 2026.

- Choices appear in **actions and activities** as well as in dialogue.
- Do not warn the player how large a consequence will be. No percentages, no "this will change everything".
- A consequence must still make sense afterwards. When the player looks back, they can trace it to what they did.
- Record every important choice as data, so that a later scene, sector or ending can react to it.
- Avoid choices whose results are identical. If a choice changes nothing later, change it or cut it.

## 3. Tone and language

- Dark comedy about ordinary people, resistance and permanent consequences.
- In-game text is Indonesian. In Sektor 4930, residents speak correct German; have a fluent speaker check it. Documentation and code follow each file's existing language.
- Death is sad, not sadistic. Kulsum's death in the rice queue is the model: what hurts is how little it matters to everyone else. The dark comedy is in the clerk who carries on, never in the children's grief.
- The regime is polite. It congratulates, thanks and reminds; it does not need to shout.
- Elites are frightening because they find this normal. They are comfortable, bored and polite, and they can say truthfully that the system prevents war.
- Do not promise the player an easy revolution. Destroying the system would bring war back, so every large victory carries that question.

| What happens | What the regime calls it (examples) |
| --- | --- |
| A child is taken | *Beasiswa Teladan* |
| People are moved to another sector | *Alokasi* |
| A hunt | *Musim* |
| An experiment | *Program* |

## 4. The knowledge rule

**No resident knows that the city, the elites or other sectors exist.** They do know Menara, as the thing that filters their water. Check every line, sign, poster, object and view against this table.

| A resident may | A resident may not |
| --- | --- |
| Complain about prices, floods, queues and neighbours | Compare life here with life in the city |
| Say that the outside is poisoned by the war, and repeat other false explanations with confidence | Give the real cause, unless the story has earned it |
| Be excellent with their hands | Explain the science behind the skill |
| Notice something odd and drop it | Reach the truth in one step |
| Be proud of someone who was chosen, and of the letters that arrive | Have met anyone who came back |

Example, in the right register:

> **Bu guru:** "Banjir itu karena kita kurang bersyukur. Catat, ya."
> *("Floods come because we are not grateful enough. Write that down.")*
>
> **Citra:** "Kalau yang bersyukur, rumahnya kok ikut kebanjiran?"
> *("Then why do the grateful ones get flooded too?")*

**Order and crime:** no police, soldiers or armed guards appear inside the sector. Crime goes unanswered, and residents look after each other or do not. The regime acts through prizes, notices and polite clerks. Residents never learn that the clerks are AI unless the story has earned it.

**Dates:** the written year at the start is about 2014, and it is false. Residents rarely mention the year and do not find it important. Dress the sector as a loose early 21st century, not as an exact record of 2014.

Clues to the truth should be things the player can see and residents have learned to ignore. Let the player connect them.

### No spoilers in the game

LORE.md, this file and our design discussions are **for the makers only**. Nothing in them may reach the player as an explanation. The owner asked for this on 30 December 2026 after playing the first prototype.

This covers all text the player can see: dialogue, choices, narration, objectives, item names, notes, signs, menus and loading screens.

**Arka knows only what he has lived through.**

```mermaid
flowchart LR
    See[Arka sees or hears something] --> Feel[He reacts to it]
    Feel --> Guess[He may guess, and guess wrong]
    Guess --> Later[Later events prove or correct him]
```

- Before Arka says, thinks or chooses something, name the earlier scene where he learned it. If there is none, cut it.
- Objectives say what Arka wants now. They never reveal what matters or what the answer is.
- Item notes describe the object. They do not give the conclusion.
- Narration stays with what can be seen and heard. It does not point out that something is strange.
- What everyone in Kali Anyar believes is ordinary to them. They do not explain it to each other.
- Do not copy sentences from LORE.md or from the examples here into the game.

| Leaks (from the first prototype) | Why | Better |
| --- | --- | --- |
| Narration: "Kalender … menunjukkan tahun 2014. Tidak ada yang memperhatikannya." | A lore note read aloud | Show a calendar on the wall and say nothing |
| Item: "Surat Bapak. Bukan cara Bapak menulis." | Gives the conclusion | "Surat Bapak. Bulan ini." |
| Objective: "Cari tahu: ke mana anak-anak teladan pergi?" | Tells the player what the mystery is | "Tanya Mbak Marta soal Rizal" |
| Kulsum: "Itu dari luar. Di luar kan tidak ada yang hidup." | Explains the premise to someone who shares it | "Matikan, Ka. Matikan." |

### Natural dialogue

- People speak to get something, avoid something or pass the time, not to inform the player.
- Let them interrupt, dodge, change the subject and leave sentences unfinished. Use everyday spoken Indonesian: *nggak, udah, kok, sih, deh*.
- Not every line is clever. If every character speaks in punchlines, none of them sounds real.
- Read each scene aloud. Rewrite any line nobody would say.

## 5. Content limits

- **Nothing sexual involving anyone under 18**, shown, implied or described. Arka is 16 and Citra is 7.
- Sexual slavery is never shown. It may only be implied, through the testimony of adult survivors.
- Massacre and hunting are shown through their traces and consequences. Do not make them a spectacle or a reward for the player.
- Kulsum's death is not gory or sadistic. Do not linger on injury or on her body.
- Whether a child can die in the story is **Open**. Ask the owner.

## 6. Dignity

- Residents are poor because the sector is run that way. They are never stupid, lazy or dirty by nature. When they turn violent, show the fear and loss that drove them there.
- Practical intelligence is everywhere: repairs, trade, care, jokes.
- Define elites by power and by where their money comes from, never by ethnicity or religion. Other sectors hold other nationalities; treat each with the same care as the kampung.
- In Sektor 4930, suspicion of foreigners comes from a sealed, uniform society that has never met one. It is not a trait of Germanic people. Residents there are captives too.
- Faith is part of daily life here. The regime may misuse religious language; the faith itself is not the joke.

## 7. Stay original

The premise touches *The Hunger Games*, *Westworld*, *The Truman Show* and *Silo*. What is ours is the Indonesian kampung, its dark comedy, and neighbours who pay for each victory. When a scene could belong to one of those works, rebuild it from the kampung.

## 8. What the current build contradicts

The newest world is on branch `claude/project-thread-2x8q0x`, not on `main`. These items were built before the lore changed. Nothing has been altered yet; each needs a task of its own.

| In the build | Conflict | Suggested direction (proposed) |
| --- | --- | --- |
| Gerbang Kerja, with daily hours, a work card and a guarantor | Daily commuters would see the outside | Remove the commute. Keep the gate, run by AI that passes for ordinary Jakarta clerks |
| "Tanggul pengaman banjir" slogans on the wall | The official reason is now that the outside is poisoned by the war | Replace with slogans about protection from poison |
| "SEKTOR 01" and similar numbers on wall panels | Hints at other sectors and clashes with 6221 | Renumber as wall segments |
| "PUSAT KOTA 4 KM" road sign | Names a city residents do not know | Remove, or keep one worn-out copy as a clue |
| Old road that runs into the wall | Shows that something was once beyond | Keep as a clue |
| Watch posts on the wall corners | There are no police or military guards | Leave them unmanned and automated |
| Goods gate, with night trucks | Residents believe goods come from the Gudang Cadangan | Rename and dress the gate as the warehouse's delivery point |

### Residents who already fit

These people are already in the game's roster. Their traits suit the new story, but using them this way is **proposed**.

| Resident | Existing trait | Possible use |
| --- | --- | --- |
| Bayu, 8 | Draws maps on cartons | Maps are forbidden, so he is at risk too |
| Salma, 15 | Invents arithmetic games for neighbours | Could teach people to check their wages |
| Kusnadi, 76 | Retired teacher who wants children to tell him when he is wrong | May remember an earlier curriculum |
| Ratih, 42 | Reads every receipt twice | Notices numbers that do not add up |
| Marwan, 68 | Former bus driver who remembers every diversion | A route memory that no longer matches the map |

## 9. For developers

- Do not delete Hendra, the L300 or other earlier story data. Resident data and route tests use them.
- Keep story facts in data where possible, so that a changed decision does not need a code change.
- Do not put unreleased secrets in signs, logs, commit titles or screenshots that players may see early.

## 10. Check before you commit

- [ ] Everything built on is marked **Decided**.
- [ ] No player-facing text explains the lore, and Arka says nothing he has not learned in an earlier scene.
- [ ] The dialogue sounds natural when read aloud.
- [ ] No resident line, sign or view reveals the outside by accident.
- [ ] The joke is on the system.
- [ ] The content limits in section 5 hold.
- [ ] LORE.md is updated if a decision changed.
