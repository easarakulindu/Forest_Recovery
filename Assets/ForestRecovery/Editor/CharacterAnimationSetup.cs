using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ForestRecovery.Editor
{
    // Sets up the rigged characters: Generic rig, looping clips, and one shared Animator controller.
    // The four characters have the same skeleton, so one set of clips and one controller serves them all.
    internal static class CharacterAnimationSetup
    {
        internal const string Folder = "Assets/ForestRecovery/Art/RainyWorksite/";
        internal const string ControllerPath = Folder + "Characters.controller";
        internal static readonly string[] Characters = { "Ranger", "Worker", "Guard", "Manager" };
        private static readonly string[] Cycles = { "Idle", "Walk", "Run", "CrouchIdle", "CrouchWalk" };

        [MenuItem("Forest Recovery/Set up character animation")]
        public static void Run()
        {
            foreach (string name in Characters) ConfigureImport(Folder + name + ".fbx");
            Build();
        }

        private static void ConfigureImport(string path)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = true;
            importer.bakeAxisConversion = true;
            importer.optimizeGameObjects = false;
            importer.SaveAndReimport();
            // Clips exist only after the first import: loop every cycle and drop the empty default take.
            importer = (ModelImporter)AssetImporter.GetAtPath(path);
            string Cycle(string takeName) => takeName.Substring(takeName.LastIndexOf('|') + 1);
            var clips = importer.defaultClipAnimations
                .Where(clip => Cycles.Contains(Cycle(clip.name)))
                .Select(clip =>
                {
                    clip.name = Cycle(clip.name);
                    clip.loopTime = true;
                    clip.loopPose = true;
                    clip.lockRootRotation = true;
                    clip.lockRootHeightY = false;
                    clip.keepOriginalPositionY = true;
                    return clip;
                }).ToArray();
            if (clips.Length != Cycles.Length)
                throw new InvalidDataException($"{path} has {clips.Length} of the {Cycles.Length} animation cycles; found: " +
                    string.Join(", ", importer.defaultClipAnimations.Select(clip => clip.name)) + $" (type {importer.animationType}, import {importer.importAnimation}).");
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        private static AnimationClip Clip(string cycle) => AssetDatabase.LoadAllAssetsAtPath(Folder + "Ranger.fbx")
            .OfType<AnimationClip>().First(clip => clip.name == cycle);

        private static void Build()
        {
            AssetDatabase.DeleteAsset(ControllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Crouch", AnimatorControllerParameterType.Bool);
            var machine = controller.layers[0].stateMachine;

            var standing = controller.CreateBlendTreeInController("Standing", out BlendTree standingTree);
            standingTree.blendParameter = "Speed";
            standingTree.useAutomaticThresholds = false;
            standingTree.AddChild(Clip("Idle"), 0f);
            standingTree.AddChild(Clip("Walk"), 1.5f);
            standingTree.AddChild(Clip("Run"), 4.5f);

            var crouching = controller.CreateBlendTreeInController("Crouching", out BlendTree crouchTree);
            crouchTree.blendParameter = "Speed";
            crouchTree.useAutomaticThresholds = false;
            crouchTree.AddChild(Clip("CrouchIdle"), 0f);
            crouchTree.AddChild(Clip("CrouchWalk"), 2f);

            var states = machine.states.Select(entry => entry.state).ToArray();
            var standState = states.First(state => state.name == "Standing");
            var crouchState = states.First(state => state.name == "Crouching");
            machine.defaultState = standState;
            var down = standState.AddTransition(crouchState);
            down.AddCondition(AnimatorConditionMode.If, 0f, "Crouch");
            down.hasExitTime = false;
            down.duration = .2f;
            var up = crouchState.AddTransition(standState);
            up.AddCondition(AnimatorConditionMode.IfNot, 0f, "Crouch");
            up.hasExitTime = false;
            up.duration = .2f;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }
    }
}
