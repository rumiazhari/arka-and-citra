# Arka and Citra: world lore

**Full spoilers.** This file states what is true in the game world. [STORY-GUIDELINE.md](STORY-GUIDELINE.md) says how to write and build with it.

Each section carries a status:

| Status | Meaning | May it be built? |
| --- | --- | --- |
| **Decided** | The owner stated or accepted it. | Yes, when a task asks for it |
| **Proposed** | Suggested, not yet answered by the owner. | No. Ask first |
| **Open** | Nobody has settled it. | No. Ask first |

Last updated: 30 December 2026.

## The world in one picture

```mermaid
flowchart TD
    War[Ancient nuclear war] --> Founders[Founders sincerely fear another war]
    Founders --> Regime[One regime rules the whole Earth through technology]
    Regime --> Heirs[Heirs lack nothing and grow bored]
    Heirs --> Pleasure[Cruelty for pleasure becomes a system]
    Regime --> Sectors[Hundreds or thousands of sealed sectors]
    Pleasure --> Sectors
    Sectors --> S[Sektor 6221: staged 21st-century Jakarta]
    S -->|people taken as stock| Others[Other sectors]
    S --> Ignorance[Residents know nothing of the outside]
    Ignorance -->|nobody asks, nobody resists| S
```

## 1. History

**Decided**

- A nuclear war long ago destroyed the old world.
- The elites who came after it built a new civilisation, divided into hundreds or even thousands of sectors.
- The founders were sincere. They had survived the war and feared another one, and the sectors were meant to prevent it.
- Their heirs lack nothing, so they are bored, and they take it out on the people below them. Hedonism grew until it became systematic. "For peace" is now only the excuse, wrapped in euphemisms.
- One regime rules the whole Earth. Its mastery of technology makes its control extremely efficient.
- The system is all but impossible to topple. **If it were destroyed, war would certainly return.**
- The real 21st century was hundreds or thousands of years ago. The true present is ultra-futuristic.
- Technology outside is extremely advanced. Poverty inside a sector is a choice made by the people who run it.

**Proposed**

- The war is old enough for almost all of its caesium-137 to be gone. See [the decay note](#appendix-decay-note).

## 2. The sectors

**Decided**

- Each sector is a staged setting. Known themes are 21st-century Jakarta, the Victorian era, the Stone Age and a robot age. Some sectors are more advanced than others.
- Each sector holds one homogeneous nation. Sektor 6221 is Indonesian, in the style of Jakarta; other sectors hold other nationalities.
- Elites use sectors to toy with the lives of the people inside.

| Use of a sector | What the elites do there |
| --- | --- |
| Massacre | Kill the population |
| Hunting | Shoot residents for sport |
| Sexual slavery | Exploit adults without pay or consent. See [content limits](STORY-GUIDELINE.md#5-content-limits) |
| Experiments | Test on people |
| Extraction | Produce resources |
| Stock | Supply people to the other sectors. **This is Sektor 6221** |

**Proposed**

- The massacred sector was the one that learned the truth. If the secret leaks, Sektor 6221 is next.
- Rival elite owners hold different sectors. Their rivalry is a weakness the resistance can use.
- Other sectors are hinted at before the player reaches them: a letter, an object, one person who came back.
- The first version of the game includes only a few other sectors, so that each one can be made well.

## 3. Sektor 6221

**Decided**

- The sector is a uniform, staged version of 21st-century Jakarta. Its settlement is **Kali Anyar**, the kampung already in the game.
- **6221** joins +62, Indonesia's country code, and 21, Jakarta's area code. It replaces the working name "Sektor 13".
- Its hidden function is stock: its people supply other sectors.
- A giant wall closes it in on every side. The river passes through; people cannot.
- Residents, from children to the oldest, do not know that the rich city exists.
- Residents believe **the outside is still poisoned by the war** and that nothing lives there. It was true once, which makes the lie hard to disprove.
- Residents know of **Menara**, the tower, but not of the city around it. They have an answer for everything that reaches them from outside:

| What arrives | What residents believe | Clue that it is a lie |
| --- | --- | --- |
| River water | Menara filters it. They are grateful to Menara and afraid of its anger | None decided yet |
| Rice, motorbikes and medicine | They come from the **Gudang Cadangan** (Reserve Warehouse), stock left from before the war | The stock never runs out, and some of it is brand new |

- The sector has **its own calendar**, cut off from the reality outside. It represents almost nothing, and residents do not care about it.
- When the game begins, the written year is **about 2014**. That year is false.

- There are **no police and no military guards** inside. The sector is designed as a slum full of poverty and crime, and it is left unprotected on purpose, as entertainment for the elites.

**Proposed**

- Residents say "Kali Anyar". Only the elites and their staff use "Sektor 6221", because a number tells people that other numbers exist.
- Residents are not actors. The setting is staged, but their families, love and deaths are real.
- A fake sky and mist hide what is beyond the wall.

## 4. Knowledge as a cage

**Decided**

- Education in the sector is worthless on purpose. Knowledge is restricted so that people stay poor.
- Schools and clinics teach **false** knowledge rather than none. People who think they already know stop asking.
- Anyone clever who tries to improve things is made to disappear.
- The disappearance is presented as a prize, the **Beasiswa Teladan** (Exemplary Scholarship). Winners are celebrated by the whole kampung and never return.

```mermaid
flowchart LR
    Child[A child asks why] --> Teacher[A proud teacher nominates them]
    Teacher --> Prize[Beasiswa Teladan]
    Prize --> Parade[The kampung celebrates]
    Parade --> Gone[The child never returns]
    Gone --> Fewer[Fewer people ask why]
    Parade --> Hope[Other parents hope for the prize]
    Hope --> Teacher
```

| Knowledge | Rule | Example |
| --- | --- | --- |
| Hand skills | Allowed, because the kampung cannot run without them | Patching tyres, sewing, cooking, reading notices |
| "Why" questions | Forbidden | History, maps, science, medicine, how to work out a fair wage |
| Explanations | Replaced with false ones | School teaches that floods come because residents are not grateful enough |
| Medicine | Replaced with ritual | The puskesmas gives the same pill for every illness |

**Proposed**

- Scholarship winners go to the experiment sector, where a clever person is worth most.

## 5. Outside the wall

**Decided**

```mermaid
flowchart LR
    A[Sektor 6221] --- W1[Wall and gate]
    W1 --- D[Death zone, several kilometres]
    D --- G[Government block: management and portal]
    D --- W2[Wall and gate]
    W2 --- B[Next sector]
```

- A **death zone** surrounds the sector. It looks empty and ruined.
- The regime knows the wall could be brought down one day. The death zone is for that day: rebels who get out see only emptiness and destruction, lose hope, and conclude that the world really has ended. It has not.
- Inside the death zone stand **government facilities**, an ultra-advanced block that manages the sector and holds the portal into it.
- The government side is controlled by computation and automation so tightly that nobody in it can defect.
- Anyone who leaves through the gate is in fact directed **only by AI**, which appears normal for the Jakarta of that time.
- Several kilometres on, across the death zone, lies another sector with the same arrangement. The pattern repeats over the whole Earth.

**Proposed**

- Beyond the barren ground the land turns to green forest, where the lie starts to break down, and past it stands the elite city. A second proposal places the city far away, reached through the portal in the government block.

## 6. The elite city

**Decided as a vision. Not approved for planning or building.**

- A truly multi-level city in the manner of Chongqing, with modern Indonesian skyscrapers and rich materials.
- A grand waterfall, shady trees, calm and very beautiful gardens.
- AI, robot helpers and flying cars.
- **Menara**, the tower, stands out here and will appear in the game.

The earlier "Kota Taman" plan is not approved. Do not build from it.

## 7. Arka, Citra and Episode 1

**Decided**

- **Citra**, 7, is gifted and has begun to ask "why".
- Her teacher is proud and nominates her for the Beasiswa Teladan. This is the trigger of Episode 1.
- The player controls **Arka**, 16. He senses that something is wrong. He tries to hide his sister's gift and find out where the winners go.
- **Their father** was clever and loved building things, with an engineer's talent. The regime saw that as dangerous.
- **Kulsum** is their mother. She **dies in Episode 1**. Her death is pitiful, not sadistic, and there is no blood:
  1. Because of the trouble Arka and Citra cause, the rice ration is cut. Residents panic and scramble for it.
  2. Kulsum queues for her children's sake and is pushed to the ground. Nobody means to kill her, and nobody stops to help.
  3. Arka finds her after the crowd has gone. She looks asleep, and her hand still holds a small bag of rice for Citra.
  4. The next day the queue reopens on the same spot. The clerk only says: *"Maju, maju, jangan melamun."* ("Move along, move along, no daydreaming.")
  5. That night Arka has to cook the rice for Citra.
- Two years ago their father was "chosen" to work for the good of the sector. He never came back.
- His letters still arrive every month, but Kulsum has begun to feel that this is not how her husband writes. So when Citra is chosen too, she has reason to be both proud and suspicious.
- At the start Kulsum does not know the truth. She hides one thing her husband built: a small, forbidden **radio** she has never dared to switch on.
- In Episode 1 the radio picks up a broadcast from outside the wall, where nothing should be alive.

```mermaid
flowchart LR
    Why[Citra asks why] --> Nominated[She is nominated]
    Nominated --> Arka{Arka senses something wrong}
    Father[Father was chosen and never returned] --> Arka
    Arka --> Hide[He hides her gift]
    Hide --> Search[He looks for past winners]
    Radio[The hidden radio picks up a broadcast] --> Learn
    Search --> Learn[He gains forbidden knowledge]
    Learn --> Stronger[More options]
    Learn --> Suspicion[More suspicion]
    Suspicion --> Neighbours[Neighbours pay the price]
    Neighbours --> Ration[The rice ration is cut]
    Ration --> Queue[Kulsum dies in the rice queue]
```

**Proposed**

- Knowledge works as contraband in play: the more the player learns, the stronger they become and the more the regime suspects them.
- Daily danger comes from thugs and neighbours, since there are no police. The regime only watches, through AI.
- The father's homemade radio is the one thing the AI does not recognise.

**Open**

- Who is broadcasting, and what the broadcast says.
- What exactly Arka and Citra do that gets the ration cut, and when in the episode Kulsum dies.
- How the radio reaches Arka.
- Where their father is now, whether he is alive, and who writes the letters.
- Whether he keeps the name Hendra from the earlier story.
- What happens if Citra accepts the prize.
- How long Citra has before she is taken.

## 8. After Episode 1: travel, consequences and endings

**Decided**

- The player can travel to and play in **other sectors**.
- Near the end the player can visit the **city where the regime lives**, the ultra-elite city.
- Sektor 6221 can still be visited after leaving it, unless the player's actions have changed it.
- There is no single fixed ending. **The ending follows the player's progress and choices** throughout the game.
- The player is **not told how large a consequence will be**. They act without knowing where it leads.

```mermaid
flowchart LR
    Act[A choice in dialogue or action] --> Hidden[Consequence builds out of sight]
    Hidden --> Fate[A sector or a person changes]
    Fate --> Return[The player returns and sees it]
    Return --> Act
    Hidden --> Ending[Ending]
```

Possible fates of 6221, given by the owner as examples and not a final list:

- It is still standing and can be visited.
- It lies in ruins because the player breached the wall.
- Bored elites have turned it into a place for hunting and massacre.

**Proposed**

- Travel runs through the portal in the government block: from 6221 to another sector, on to the regime's city, and back to 6221.
- Small choices do not branch the story at once. They add up quietly into a few large states, such as the fate of 6221.
- A large consequence is never announced, but a small sign always comes before it.
- Three possible directions for an ending: join the elites while 6221 goes on suffering; destroy the system and bring war back; or return to 6221 and teach people in secret.

**Open**

- Which sectors can be played after the second one.

### The second sector: Sektor 4930

**Decided**

- **4930** follows the pattern of 6221: 49 is Germany's country code and 30 is Berlin's area code. An attentive player can guess how the regime numbers the world.
- The second sector Arka visits is staged as the **Victorian era**. Its people are a homogeneous **Germanic** nation.
- Arka and **Citra** are there together. They **cannot understand the language**.
- They must **hide who they are**. In a society where everyone is alike, two foreigners are suspected at once.
- Its people are victims of lies too, not villains. They were taught that foreigners carry "poison" from outside.
- To hide, Arka and Citra cover their faces, work in dark places such as chimneys and coal stores, and choose whom to trust.
- **Language is the core of play here:**
  - At first all dialogue is in German without translation. The player reads tone, gestures and the things people point at.
  - Words heard often become understandable little by little.
  - Citra learns faster than Arka. The gift that once put her in danger now saves them.
  - A wrong answer is not exposed at once. Its consequence comes later.

**Proposed**

- It contrasts with the kampung: tidy and polite, with its cruelty kept out of sight.

**Open**

- What the elites use this sector for.
- What brings Arka and Citra there.

## 9. What this replaces

**Decided** by the owner on 30 December 2026: this story replaces the story in the earlier GDD.

- The earlier outbreak story no longer applies: infected swarms, Hendra's sacrifice and the L300 journey.
- Its names and objects remain in resident data and route tests, so **do not delete them from code**.
- The GDD linked in [ACT1-RIVERBANK.md](ACT1-RIVERBANK.md) still contains the old story. Its art direction and technical foundation still stand. Its mechanics were designed around the old story, so ask the owner before building one of them.

## 10. Questions for the owner

1. What do the elites use Sektor 4930 for?
2. Where does the elite city stand in relation to the death zones, and what do residents see in the sky?
3. Who do residents think lives or works in Menara, if the outside is poisoned?

## Sources

These support how believable the mechanisms are. The world itself is fiction. Only abstracts or abstract summaries were read. Items 1, 3, 5, 6, 7 and 8 were checked in PubMed.

1. Xia, L. et al. (2022). *Nature Food* 3: 586–596. <https://doi.org/10.1038/s43016-022-00573-0>. Models soot from nuclear war causing mass food shortages in almost all countries. Used for: whoever controls food after the war controls the survivors, which is our inference.
2. Cantoni, D. et al. (2017). *Journal of Political Economy* 125(2): 338–392. <https://doi.org/10.1086/690951>. A new curriculum in China shifted students' political attitudes. Effects on behaviour were mixed. Used for: school as a tool of control.
3. Rozenblit, L. & Keil, F. (2002). *Cognitive Science* 26(5): 521–562. <https://doi.org/10.1207/s15516709cog2605_1>. People believe they understand how things work better than they do. Used for: false explanations quiet questions, which is our inference.
4. de Walque, D. (2005). *Population and Development Review* 31(2): 351–368. <https://doi.org/10.1111/j.1728-4457.2005.00069.x>. Educated and urban people had higher mortality under the Khmer Rouge. Used for: regimes that target the educated.
5. Mani, A. et al. (2013). *Science* 341: 976–980. <https://doi.org/10.1126/science.1238041>. Money worries reduced cognitive performance in the same people. Used for: residents are held down by conditions, not by lack of ability.
6. Bandura, A. (1999). *Personality and Social Psychology Review* 3(3): 193–209. <https://doi.org/10.1207/s15327957pspr0303_3>. Sanitised language and diffused responsibility make cruelty easier. Used for: elite speech.
7. Haslam, N. (2006). *Personality and Social Psychology Review* 10(3): 252–264. <https://doi.org/10.1207/s15327957pspr1003_4>. Dehumanisation as an everyday process that treats people as animals or objects. Used for: "stock".
8. Smith, L. & Yu, C. (2008). *Cognition* 106(3): 1558–1568. <https://doi.org/10.1016/j.cognition.2007.06.010>. Infants learned word meanings by matching words and objects across many ambiguous situations. Used for: learning the language of Sektor 4930.

## Appendix: decay note

Caesium-137 has a half-life of about 30 years ([CDC](https://www.cdc.gov/radiation-emergencies/hcp/isotopes/cesium-137.html)). The date of the war is not decided. Taking 300 years as an example, the share that remains is

$$\frac{N}{N_0}=\left(\frac{1}{2}\right)^{t/T_{1/2}}=\left(\frac{1}{2}\right)^{300/30}\approx 0.001$$

This makes "it was poisoned once, and mostly is not now" plausible for this isotope. It does not cover longer-lived isotopes or say that any given place would be safe.
