# Worksite Recon

Open the project with Unity 6000.6.5f1. Choose **Forest Recovery → Open Worksite Recon** and press **Play**. The scene is also at `Assets/ForestRecovery/Scenes/WorksiteRecon.unity`. The opening planting prototype has its original menu item.

## Play the mission

1. Follow the lighter path. Hold **Ctrl** to duck under the timber. Use **Space** to jump in the open. Walking, jumping and landing can draw attention, so crouch as you approach the worksite.
2. From the edge of the worksite, look toward the teal south lure and press **Q** when it says **SEND BIRD**. Wait for the call before crossing toward the yellow key. Use cover and press **E** at the key. The bird comes back after each call and can be sent again after its cooldown.
3. Cross back to the forest by going around the south end of the low timber barrier. The teal lookout ring banks the key. Approach the tree with teal climbing holds and press **C**. From the platform, aim toward the cut stumps beyond the timber screen and press **F** when the marker says **EVIDENCE READY**. You can also circle the screen on the ground, where patrols can see you.
4. Press **C** at the perch to climb down. Return to the extraction ring and press **E**. The result shows whether you stayed unseen, slipped away after suspicion, or completed the mission after a retry.

| Input | Action |
| --- | --- |
| WASD | Move relative to the camera |
| Hold Ctrl | Crouch, slow your movement and use low cover |
| Space | Jump while standing on the ground or a platform |
| C near the teal climbing holds or perch | Climb the lookout tree or descend |
| Right mouse drag or left/right arrows | Orbit the camera |
| Escape | Release mouse look |
| Q while aiming at a lure | Send the bird to distract nearby workers |
| E / F | Interact with key or extraction / photograph framed evidence |
| R / T | Retry from last checkpoint / restart the whole mission |

## How the worker AI works

Each worker has vision, hearing and a finite-state machine. Vision checks distance, angle, height and solid cover. Walking, jumping and landing produce sound events. The bird sends a sound event from the chosen lure. A worker with enough visual suspicion radios the ranger’s last seen position to nearby workers. They investigate that position even if they never saw the ranger themselves.

Workers use the scene’s baked Unity NavMesh to route to patrol points and investigate around obstacles. A worker that loses sight of the ranger travels to the last seen position, scans the area and returns to patrol. Check the lamps for feedback. Green means patrol. Cyan means the worker is moving to a bird call. Yellow and red indicate investigation or increasing suspicion.

## Team handoff

- **Role 2:** The patrol waypoints, bird lures, checkpoint, tree anchors and photo subject are editable objects. Leave clearance around each tree anchor and validate the camera angle at its perch. Re-bake the `NavMeshSurface` on **Worksite greybox** when changing ground or obstacle colliders.
- **Role 3:** `WorksiteMission.onMissionCompleted` fires when extraction is complete. Read `EvidencePhoto` before unloading the scene if the campaign needs it. Authority reporting, newspaper updates and campaign transitions can use that event. If expanding the companion system, the bird code emits a separate `CalledAtLure` event for other listeners.

## Learn it in small increments

1. **Jumping:** Find `jumpHeight` on the Ranger Motor. Try `0.75` and `1.5` in Play Mode. Then trace the grounded check and upward velocity in `RangerMotor.Update()`.
2. **Climbing:** Inspect the lookout’s `foot`, `railTop` and `perch` objects. The climber moves through those anchors while temporarily taking control from the walking code. Try moving the perch anchor a small amount in a test scene.
3. **Distraction:** Follow **Q** from `WorksiteMission.CommandAnimal()` to `AnimalDistraction.Send()`. Watch how the event reaches `LoggingWorker.Hear()` when the bird arrives. Try changing the cooldown.
4. **Worker AI:** Pick one worker and follow `Tick()`, `Hear()` and `MoveTo()`. At each step, identify what the worker knows, what state that puts it in and where it decides to go. Test the worker by showing yourself briefly and hiding before the alert fills.
