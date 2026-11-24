# Worksite Recon

Open the project with Unity 6000.6.5f1. Choose **Forest Recovery → Open Worksite Recon** and press **Play**. The scene is also at `Assets/ForestRecovery/Scenes/WorksiteRecon.unity`. It is a separate greybox for the first stealth mission. The Stage 1 planting demo is still available from its original menu item.

## Play the mission

1. Follow the lighter path and hold **Ctrl** to duck under the low timber. Reach the yellow key at the equipment station and press **E**.
2. Continue along the path to the teal lookout ring to bank the key at the checkpoint. From the ring, look slightly right toward the cut stumps. Press **F** when the evidence marker says **EVIDENCE READY**. You need a clear view with the subject near the middle of the screen.
3. Turn back or walk back down the same path to the teal extraction ring. Press **E** to finish. The end screen records that the key and evidence are ready for reporting.

| Input | Action |
| --- | --- |
| **WASD** | Walk relative to the camera |
| Hold **Ctrl** | Crouch to pass under low obstacles or hide behind low cover. Crouch reduces worker sight range and detection speed. |
| Hold **right mouse** and move, or use **left/right arrows** | Turn the camera |
| **Escape** | Release the mouse from camera look |
| **E** | Take the key or use extraction |
| **F** | Photograph the evidence subject |
| **R** | Retry from the lookout after reaching it with the key, or from the start beforehand |
| **T** | Restart the whole mission |

Workers watch a cone in front of them. When the HUD shows **IN SIGHT**, the alert bar fills. Solid cover blocks sight. Crouching lowers the ranger's sight target so the low timber barrier can hide the ranger. To try detection deliberately, approach a worker in the open and watch the alert bar. At full alert, press **R**. If you banked the key at the lookout, that objective stays complete. Evidence acquired after the checkpoint is reset on retry. The photo preview stays in memory for the current run.

## Team handoff

- **Role 2:** The scene's worker routes, cover, start, checkpoint, photo subject and extraction are editable objects. Edit the saved scene or assign equivalent objects on a new level. Align the lookout's forward direction toward the evidence subject so a retry points the camera in a useful direction. Keep each worker waypoint segment clear of solid obstacles.
- **Role 3:** Connect `WorksiteMission.onMissionCompleted` to the campaign controller when it is ready. The event fires once when the ranger completes extraction. Read `EvidencePhoto` while the scene is still loaded if the campaign needs it. Store any persistent outcome before changing scenes and make it safe for a player to replay a mission. Authority submission, newspaper updates and campaign transitions belong to the campaign layer.
- The prototype follows a fixed key → evidence → extraction objective order. The second mission still needs its area and objectives. The photo requires a graphical play session for the thumbnail. Headless tests verify the framing and evidence objective without a rendered image.

## Learn it in small increments

1. **Movement:** Open `RangerMotor.cs` and find `Update()`. It reads WASD, rotates the direction to match the camera and passes the movement to `CharacterController.Move`. In the Inspector, change the Worksite ranger's **Walk Speed** to `3.5`, play for one minute and explain what changes. Restore the original `4.5` afterward.
2. **Crouch and cover:** Read `UpdateCrouch()` next. The capsule gets shorter and its centre moves down by half the height change, keeping the feet at the same level. Try standing and crouching behind the timber cover. In `LoggingWorker.cs`, trace the distance, facing-angle and line-of-sight checks in `CanSee()`.
3. **Patrol and alert:** Follow `Tick()` in `LoggingWorker.cs`. The same worker can patrol, investigate a sighting, search and return. Change **Detection Seconds** on one worker and predict how the alert will behave before testing it.
4. **Mission state:** In `WorksiteMission.cs`, track `Objective` from `TakeKey` to `Complete`. Then read `RetryCheckpoint()` and explain why the key can stay taken while the photograph is lost. Try pressing **T** at that point to compare a full restart.

The Play Mode test class `WorksiteMissionTests` gives three reproducible examples. It walks the authored route with keyboard events, checks cover and detection, and verifies that checkpoint retry preserves the key while resetting later evidence. Validation in Unity 6000.6.5f1 passed 3 Edit Mode tests, 7 headless Play Mode tests and 3 graphical mission tests. The graphical run also captured a rendered evidence photo. The runs used Editor Play Mode.
