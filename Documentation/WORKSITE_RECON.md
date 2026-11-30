# Mission 1 — Rainy Worksite

Choose **Forest Recovery → Open Mission 1 (Rainy Worksite)** in Unity and press **Play**. The fortified layout is the first scene in Build Profiles. [View the annotated map](Evidence/mission01-fortified-worksite-map.png).

1. **Cutline.** You start crouched inside a bush. Hold **Ctrl** to stay low while moving. Climb the survey tree with **C**, then **W**, and take three photos with **F**. Once the evidence is captured, use **E** at the yard main gate or the low side entrance.
2. **Transport yard.** Watch for workers, clerks, drivers, and the smaller guard detail. Take the transport keys, then use the two marked lockout panels to stop the conveyor and packer. Enter the inner camp through its main gate or low entrance. Hold **Ctrl** through low entrances. Once a wall opens, both entrances remain open for backtracking.
3. **Inner camp and escape.** Visit the four tents for the transport ledger, illegal permits, survey plan, and meeting recording. Hold **E** through the recording. When the alarm sounds, hold **Shift** to sprint through the marked emergency exits. Reach the treeline and report the evidence at the creek radio with **E**.

**R** restores the entry checkpoint selected at each wall, or the start of the chase after the recording. **T** restarts the whole mission. The scene contains 110 workers, drivers, unarmed guards, and managers. The escape uses the full roster. The characters still use prototype movement, and the meeting dialogue is synthesized.

The shipped scene is `Assets/ForestRecovery/Scenes/Mission01_FortifiedWorksite.unity`. Its hierarchy has separate roots for the cutline, transport yard, inner camp, and escape corridor. The earlier long-route version remains available as `Mission01_RainyWorksite.unity`.

The editable Blender source is at `ArtSource/Mission01/RainyWorksiteModels.blend`. Each model has its own collection. Unity uses the FBX files in `Assets/ForestRecovery/Art/RainyWorksite`. To regenerate the kit from code, run `blender -b -t 4 -P ArtSource/Mission01/create_models.py` from the project root. This recreates the Blender file and exports. Keep the FBX filenames and Unity `.meta` files when replacing a model so the scene keeps its references.

# Worksite Recon

Open the project with Unity 6000.6.5f1. Choose **Forest Recovery → Open Worksite Recon** and press **Play**. The scene is also at `Assets/ForestRecovery/Scenes/WorksiteRecon.unity`. The opening planting prototype has its original menu item.

## Play the mission

1. Follow the lighter path. Hold **Ctrl** to duck under the timber. Use **Space** to jump in the open. Walking, jumping and landing can draw attention, so crouch as you approach the worksite.
2. From the edge of the worksite, look toward the teal south lure and press **Q** when it says **SEND BIRD**. Wait for the call before crossing toward the yellow key. Use cover and press **E** at the key. The bird comes back after each call and can be sent again after its cooldown.
3. Cross back to the forest by going around the south end of the low timber barrier. The teal lookout ring banks the key. Approach the lookout trunk and press **C** to grab the bark. Hold **W** to climb. At the top the ranger steps onto the platform. From the platform, aim toward the cut stumps beyond the timber screen and press **F** when the marker says **EVIDENCE READY**. You can also circle the screen on the ground, where patrols can see you.
4. Press **C** at the perch to grab the trunk again, then hold **S** to climb back down. Return to the extraction ring and press **E**. The result shows whether you stayed unseen, slipped away after suspicion, or completed the mission after a retry.

| Input | Action |
| --- | --- |
| WASD | Move relative to the camera |
| Hold Ctrl | Crouch, slow your movement and use low cover |
| Space | Jump from the ground or a platform. Release the bark while climbing |
| C near the bark or perch | Grab the trunk. You can also grab it during a nearby jump |
| W / S while holding the bark | Climb up or down. Release the keys to hold position |
| Right mouse drag or arrow keys | Orbit the camera. Up arrow tilts toward the canopy |
| Escape | Release mouse look |
| Q while aiming at a lure | Send the bird to distract nearby workers |
| E / F | Interact with key or extraction / photograph framed evidence |
| R / T | Retry from last checkpoint / restart the whole mission |

## How the worker AI works

Each worker has vision, hearing and a finite-state machine. Vision checks distance, angle, height and solid cover. Walking, jumping and landing produce sound events. The bird sends a sound event from the chosen lure. A worker with enough visual suspicion radios the ranger’s last seen position to nearby workers. They investigate that position even if they never saw the ranger themselves.

Workers use the scene’s baked Unity NavMesh to route to patrol points and investigate around obstacles. A worker that loses sight of the ranger travels to the last seen position, scans the area and returns to patrol. Check the lamps for feedback. Green means patrol. Cyan means the worker is moving to a bird call. Yellow and red indicate investigation or increasing suspicion.

## Team handoff

- **Role 2:** Reusable silver birch, tall alder, field maple and spreading oak prefabs are in `Assets/ForestRecovery/Art/ForestTrees`. The climbable lookout has a trunk collider, a platform collider and three editable anchors. Keep the perch sightline open when adjusting foliage. Re-bake the `NavMeshSurface` on **Worksite greybox** when changing ground or obstacle colliders.
- **Role 3:** `WorksiteMission.onMissionCompleted` fires when extraction is complete. Read `EvidencePhoto` before unloading the scene if the campaign needs it. Authority reporting, newspaper updates and campaign transitions can use that event. If expanding the companion system, the bird code emits a separate `CalledAtLure` event for other listeners.

The standing bark maps use [Bark Brown 01 by Rob Tuytel](https://polyhaven.com/a/bark_brown_01), released under CC0. The trunk and branch UVs wrap around each limb and run along its length.

## Learn it in small increments

1. **Jumping:** Find `jumpHeight` on the Ranger Motor. Try `0.75` and `1.5` in Play Mode. Then trace the grounded check and upward velocity in `RangerMotor.Update()`.
2. **Climbing** starts when `RangerTreeClimber` finds a nearby bark anchor. Press C, climb halfway with W, then let go. The ranger should hold position. Press S to return to the ground or keep holding W to reach `trunkTop`. At that point the controller moves onto `perch` and restores normal movement.
3. **Distraction:** Follow **Q** from `WorksiteMission.CommandAnimal()` to `AnimalDistraction.Send()`. Watch how the event reaches `LoggingWorker.Hear()` when the bird arrives. Try changing the cooldown.
4. **Worker AI:** Pick one worker and follow `Tick()`, `Hear()` and `MoveTo()`. At each step, identify what the worker knows, what state that puts it in and where it decides to go. Test the worker by showing yourself briefly and hiding before the alert fills.
