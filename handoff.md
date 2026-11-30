# Forest Recovery — production handoff

**Updated 30 November 2026, Asia/Colombo.** This is the current record for Mission 1. It replaces older handoff notes that described the first long-route Rainy Worksite as the active mission.

## 1. Resume here

| Item | Current state |
| --- | --- |
| Project | `/home/easara/Forest_Recovery` |
| Unity | Unity `6000.6.5f1`, URP, new Input System, Unity AI Navigation |
| Active branch | `feature/steath-mission-1` — preserve the spelling. The working tree contains important uncommitted work and unrelated user changes. Do not reset, clean, overwrite, stage, commit, or push it without an explicit request. |
| Active Mission 1 scene | [Mission01_FortifiedWorksite.unity](Assets/ForestRecovery/Scenes/Mission01_FortifiedWorksite.unity). It is first in [EditorBuildSettings.asset](ProjectSettings/EditorBuildSettings.asset). Open it through **Forest Recovery → Open Mission 1 (Rainy Worksite)**. |
| Earlier Mission 1 scene | [Mission01_RainyWorksite.unity](Assets/ForestRecovery/Scenes/Mission01_RainyWorksite.unity) is the older long-route version. Keep it as a reference, not the delivery scene. |
| Other prototypes | [WorksiteRecon.unity](Assets/ForestRecovery/Scenes/WorksiteRecon.unity) is the smaller stealth prototype. `Stage01_Greybox` remains the planting and restoration prototype. |
| Latest automated verification | **15 of 15 Play Mode tests passed** for the fortified mission. A Linux player was built successfully. The player startup log contains no exception. A complete human playthrough with normal patrols is still required. |
| Current pause point | The current fortified worksite is a playable interim layout. The user will provide a worksite map or video reference before the level layout is redesigned. Do not redesign the map or implement the new escape until that reference arrives. |

## 2. Game direction

**Forest Recovery** is a single-player, third-person, nonviolent stealth adventure. A ranger exposes illegal logging in a protected forest. The player documents the damage, infiltrates the operation, collects proof, and later helps the forest recover with animal companions.

The game should feel authored and phase-based rather than like an open-world checklist. Each area has a focused purpose and a forward objective. Once a phase is cleared, the player can normally backtrack into the previous phase to pick up missed evidence. The mood is wet, rainy, tense, and grounded, with a stylised but believable visual language.

Core design rules:

- No lethal or combat-focused gameplay. Guards and workers are unarmed gameplay obstacles.
- The ranger uses stealth, observation, climbing, photography, evidence collection, animal help, and nonviolent disruption.
- Workers and guards must read differently. Workers are busy with logging tasks, drivers, clerks, or resting. Guards control the secure perimeter and office camp.
- Build original content. References guide pacing and feeling, not copied level geometry, story, characters, or assets.

## 3. Mission 1 — intended experience

### Mission story

The ranger enters a protected forest that is being illegally logged. They must collect visual proof of the destruction, infiltrate a transport and storage yard, sabotage selected equipment using fictional game interactions, enter the secure four-tent office camp, and secure the final evidence. Recording the managers' conversation exposes the ranger and starts an urgent escape. Animal friends are waiting outside the site. The ranger mounts a horse or elephant and escapes into the forest to end the mission.

### Stealth phase plan

| Phase | Area and atmosphere | Player objectives | Route and design requirements |
| --- | --- | --- | --- |
| **1 — Cutline approach** | The ranger starts crouched in a bush at the outer tree-cutting area. Workers fell and process trees. | Photograph the destroyed cutline, protected boundary, and tagged timber. | Sneak around workers and use vegetation, logs, and elevation as cover. Find either a main gate or low stealth entrance into the next wall. |
| **2 — Transport and storage yard** | A wooden logging yard containing log transport, machinery, parked vehicles, clerks, drivers, resting workers, and a lighter guard presence than the office. | Steal transport keys. Use fictional lockout or tampering interactions to stop machinery such as the conveyor and packer. | The area should feel crowded rather than militarised. Both a main gate and a low stealth entrance connect it to the cutline and to the office camp. Cleared entrances remain open for backtracking. |
| **3 — Inner office camp** | A strongly guarded compound at the centre of the operation, inside its own wall. Four large tents form the main office. | Take the confidential transport ledger, illegal permits, and plan-map evidence. Hold the recorder near the managers' conversation in the fourth tent. | Guards operate both inside and outside the wall. The player can enter by a main gate or stealth entrance after clearing the yard. |
| **4 — Exposure and escape** | The recording completes. The ranger is spotted outside the meeting tent and the site erupts. | Reach the waiting animal companion and ride into the forest. | This is a scripted high-speed escape, not a return to slow stealth or a radio-report task. Use a controlled chase route with clear choices and cinematic momentum. |

### Escape sequence to build after the new map reference

The escape takes its **pacing concept** from the supplied *Call of Duty: Modern Warfare 2 Remastered* rooftop-escape reference, not its content or layout.

1. The recording completes and the ranger is caught just outside the tent.
2. A large visible crowd of workers and guards pursues. The feeling is a swarm, but the gameplay must use a performance-safe active subset and staged background crowds.
3. Pursuers attack from the sides or cut across the route. Each threat has a readable cue and a fair response.
4. The ranger can jump an obstacle or fallen person, slide beneath a barrier, turn down an alternate side lane, or climb to a roof and continue above the crowd.
5. The escape route rises and falls through camp structures, log-yard obstacles, roofs, and outer-wall exits. It should be a sequence of short, readable traversal beats rather than one straight corridor.
6. Beyond the final wall, animal companions are waiting. The ranger mounts a horse or elephant, rides into the forest, and the mission ends.

Required movement and encounter systems for that phase:

- sprint with stamina or clear pacing limits only if needed for fairness
- slide, jump, climb or mantle, and rooftop traversal
- telegraphed side-tackle and cut-off encounters with safe avoidance windows
- checkpointing at major escape beats
- pursuit roles, crowd staging, despawn or substitution rules, and performance profiling
- a mount interaction, short exit ride, and mission-complete sequence

## 4. What is implemented now

### Fortified Worksite interim build

The current build implements a three-zone, nested-walls interpretation of the mission:

- Start in concealed cover in the cutline and take three evidence photos.
- Enter a transport yard through either a main gate or low side opening.
- Take transport keys and lock out a conveyor and packer through fictional panels.
- Enter a four-tent inner camp by a main gate or low opening.
- Collect a transport ledger, illegal permits, a survey plan, and a manager recording.
- After recording, trigger an alarm and a simple sprint along emergency markers toward a creek-side radio.

The current scene contains **14 ordered objective steps** and **110 prototype NPCs**. It includes workers, drivers, guards, and managers, rain, puddles, fog, alarms, temporary dialogue, cover bushes, gated phases, and baked NavMesh. Cleared gates stay open so the player can return to an earlier zone.

### Models, art, and audio

- Original editable model source is [RainyWorksiteModels.blend](ArtSource/Mission01/RainyWorksiteModels.blend).
- Exported FBX models are in [Assets/ForestRecovery/Art/RainyWorksite](Assets/ForestRecovery/Art/RainyWorksite): ranger, worker, guard, manager, bird, loader, hauler, generator, and conveyor.
- The fortified camp uses original tents, gates, walls, evidence props, rain, wet-site materials, a survey-plan texture, a temporary alarm, and temporary manager dialogue.
- The earlier project also contains tree, bark, log, cut-grain, climbing, camera, bird-distraction, and woodland work. Preserve associated `.meta` files when replacing art.

### Important implementation files

| File | Purpose |
| --- | --- |
| [FortifiedWorksiteBuilder.cs](Assets/ForestRecovery/Editor/FortifiedWorksiteBuilder.cs) | Creates the fortified interim layout when no saved fortified scene exists. It deliberately refuses to overwrite an existing scene. Edit the saved scene or create a safe replacement workflow before rebuilding. |
| [MissionOneBuilder.cs](Assets/ForestRecovery/Editor/MissionOneBuilder.cs) | Mission menu entry, shared mission construction helpers, rain, and legacy rainy-scene support. |
| [MissionOneModels.cs](Assets/ForestRecovery/Editor/MissionOneModels.cs) | Applies the original exported actor and machinery models to the scene. |
| [WorksiteOperation.cs](Assets/ForestRecovery/Runtime/WorksiteOperation.cs) | Ordered Mission 1 tasks, gates, photos, equipment shutdowns, recording, checkpoints, and the current basic escape state. |
| [WorksiteMission.cs](Assets/ForestRecovery/Runtime/WorksiteMission.cs) | HUD, input integration, detection, evidence framing, mission state, and pursuit integration. |
| [LoggingWorker.cs](Assets/ForestRecovery/Runtime/LoggingWorker.cs) | Patrol, perception, investigation, pursuit, and return-to-patrol behaviour. It has no tackle, crowd-director, or escape-archetype system yet. |
| [RangerMotor.cs](Assets/ForestRecovery/Runtime/RangerMotor.cs) | Third-person movement, crouch, jump, and sprint. Slide and escape-specific traversal are not implemented yet. |
| [MissionOneOutlineTests.cs](Assets/ForestRecovery/Tests/PlayMode/MissionOneOutlineTests.cs) | Automated coverage for the fortified phase gating and current chase-to-extraction flow. Update it when the escape design changes. |
| [WORKSITE_RECON.md](Documentation/WORKSITE_RECON.md) | Current interim scene play guide. Update this after the post-reference map redesign. |

### Current controls

| Input | Current action |
| --- | --- |
| WASD | Move relative to camera |
| Ctrl | Crouch and use low entrances or cover |
| Shift | Sprint during the current escape |
| Space | Jump |
| C, then W or S | Grab and climb the lookout tree |
| E | Interact with objectives and hold to record the meeting |
| F | Photograph framed evidence |
| Q | Send bird to a marked lure |
| R / T | Retry checkpoint / restart mission |

## 5. What must happen next

### Immediate next action

1. Receive and analyse the user's logging-worksite map or video reference.
2. Translate that reference into an original site plan with dimensions, sightlines, routes, intended rooftop and climbable structures, and the placement of both entrances at each wall.
3. Present the proposed replacement map and escape-beat plan for confirmation before altering the saved fortified scene.

### Build sequence after approval

1. **Replace the interim map safely.** Preserve the current scene as a reference or make a new versioned scene. Do not run `FortifiedWorksiteBuilder.Build()` against the saved scene because it throws instead of overwriting it.
2. **Rebuild stealth spaces.** Make the cutline, working yard, and central office camp match the approved reference. Keep the phase gates, the two entrances per wall, clear fallback routes, backtracking, and readable evidence placement.
3. **Make the controlled escape route.** Add short traversal beats, side lanes, roofs, jumps, slides, obstacles, climb points, checkpoint beats, and a path to the animals.
4. **Add chase direction.** Create a crowd director and encounter archetypes instead of asking all 100-plus agents to run directly at the player. Reserve full NPC counts for visual crowd staging where possible.
5. **Add movement and mount mechanics.** Implement slide, robust mantle or rooftop movement, tackle avoidance, collision rules, retry behaviour, animal arrival, mount interaction, and exit ride.
6. **Replace temporary presentation.** Add animation, stronger character readability, final sound cues, final dialogue, cinematic camera or cutscene work, and final environment dressing only after the route is fun and reliable.
7. **Verify and package.** Update automated tests, run a human playthrough, profile the crowd chase, bake NavMesh, build a standalone player, and capture evidence of the finished path.

### Validation checklist

- [x] Automated Play Mode verification for the current fortified build, 15 of 15 passing.
- [x] Linux build created and started without a recorded exception.
- [ ] Normal player playthrough of the current fortified mission.
- [ ] Check that all evidence can be collected in any valid backtracking order once a zone is unlocked.
- [ ] Post-reference mission-map review and approval.
- [ ] Escape prototype tested for readability, fairness, collision stability, and crowd performance.
- [ ] Updated Play Mode tests for the final escape and mount ending.
- [ ] Final standalone build and final user playthrough.

## 6. Corrections and lessons learned

| Earlier assumption or attempt | What was wrong | Correct direction |
| --- | --- | --- |
| Mission was treated like an open worksite with a long journey to a creek radio. | The user wants a focused, sequential stealth mission like a Tomb Raider or Spider-Man mission, not an open-world route. | Use contained phases, clear gates, unlockable backtracking, and a deliberate finale. |
| Current post-recording escape is a straight emergency corridor to a radio. | It does not express the intended panic, crowd pressure, traversal choice, rooftop running, or animal escape. | Replace it after the map reference with a designed chase route ending at horse or elephant companions. |
| All 100-plus NPCs were allowed to pursue as the current simple chase. | It communicates scale, but is not enough for authored encounters and can create performance or readability issues. | Use visible background crowds plus a smaller directed set of active pursuers and encounter roles. |
| The first worksite map was built before a suitable real-world worksite reference was chosen. | The geometry may not support convincing yard operations or the new rooftop escape. | Pause map changes until the reference is reviewed, then design from an original interpretation of it. |
| Original map documentation described the long Rainy Worksite route as current. | It became outdated after the fortified scene became the first build scene. | Treat the fortified scene as the current interim build and update all documentation after the final map is approved. |
| Previous art studies occasionally missed the requested look. | Early tree forms were too low-poly or too solid, bark projection distorted on branches, and a ladder did not fit the requested trunk-climbing interaction. | Preserve the corrected open-canopy foliage, wrapped bark, trunk climb, and readable rainy-worksite art direction. |

## 7. Skills and toolchain requested by the user

These are the desired AAA-production toolchain directions. Listing them here does **not** mean every library is already installed, licensed, or integrated. Assess compatibility, licensing, target platform, and Unity integration before adopting each one.

| Toolchain | Intended role in Forest Recovery | Current integration state |
| --- | --- | --- |
| JoltPhysics | Physical interactions, traversal props, and believable dynamic objects. | Requested. Not integrated. |
| RecastNavigation | Advanced navigation and crowd-path support. | Requested. Unity AI Navigation is currently used. |
| FastNoise2 | Terrain, biome, and natural variation generation. | Requested. Not integrated. |
| Material Maker | Procedural wet wood, bark, ground, metal, and prop materials. | Requested. Current materials are Unity-authored placeholders. |
| Terrain3D | Terrain authoring and large natural landscapes. | Requested. Must assess its engine compatibility before use. |
| Ozz-animation | Efficient skeletal animation runtime. | Requested. Not integrated. |
| Effekseer | Rain, mist, debris, alarm, and cinematic visual effects. | Requested. Not integrated. |
| UnityVoxelTools | Destructible or editable voxel terrain and environmental interactions. | Requested. Not integrated. |
| meshoptimizer | Optimised meshes and LOD processing for dense worksite scenes. | Requested. Not integrated. |
| The Forge | High-performance graphics framework and rendering experiments. | Requested. Not integrated. Unity URP is the current renderer. |

### Active skills and reference workflow

- **Agent Reach** is installed for read-only inspection of public reference links, including YouTube transcripts and metadata. Use it when the user supplies a YouTube, Instagram, or similar link. Do not use it to sign in or bypass access restrictions.
- **Blender** is the current model-authoring tool. Keep editable sources under `ArtSource/` and exported Unity assets under `Assets/ForestRecovery/Art/`.
- **Unity 6000.6.5f1** with URP and Unity AI Navigation is the active runtime stack. Treat outside tools as evaluated additions, not automatic replacements.
- When a video reference is supplied, summarise its gameplay grammar in original words, extract level-design requirements, then propose an original implementation. Do not recreate the reference video or its exact level.

## 8. Operational notes

- Preserve all `.meta` files with Unity assets. Missing metadata can break scene references.
- The working tree is intentionally dirty and includes user-originated changes. Inspect `git status --short` before any source-control action.
- Keep builds and large temporary captures out of the repository unless the user asks otherwise. Available disk space is limited.
- The temporary manager dialogue and alarm are placeholders. Do not claim final voice acting, final art, or a fully polished manual playthrough.
- Keep the mission nonviolent. Equipment disruption must remain clearly fictional and safe in the game context.

## 9. Useful paths

- [Current mission scene](Assets/ForestRecovery/Scenes/Mission01_FortifiedWorksite.unity)
- [Current mission NavMesh](Assets/ForestRecovery/Scenes/Mission01_FortifiedWorksiteNavMesh.asset)
- [Current map image](Documentation/Evidence/mission01-fortified-worksite-map.png)
- [Current interim play guide](Documentation/WORKSITE_RECON.md)
- [Mission models source](ArtSource/Mission01/RainyWorksiteModels.blend)
- [Mission model exports](Assets/ForestRecovery/Art/RainyWorksite)
- [Current automated-test log](Logs/Mission01Fortified/final-playmode.xml)
- [Linux build log](Logs/Mission01Fortified/linux-build.log)

The next productive step is to inspect the user's chosen worksite reference and turn it into an approved original map plan. Until then, the current fortified scene is the baseline to preserve.
