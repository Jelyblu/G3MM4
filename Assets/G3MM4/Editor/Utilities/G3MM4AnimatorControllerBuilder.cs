using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace G3MM4.Editor.Utilities
{
    /// <summary>
    /// Builds the G3MM4 <see cref="AnimatorController"/>: Idle / Walk /
    /// Dance state machine with an <c>IsMoving</c> bool driving idle↔walk
    /// and a <c>Dance</c> trigger from any state back to idle at exit.
    /// Deletes any existing controller at the same path so re-running the
    /// generator is idempotent.
    /// </summary>
    public static class G3MM4AnimatorControllerBuilder
    {
        public const string MovingParameter = "IsMoving";
        public const string DanceParameter = "Dance";

        public static AnimatorController BuildAndSave(
            string controllerPath, AnimationClip idle, AnimationClip walk, AnimationClip dance)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null)
                AssetDatabase.DeleteAsset(controllerPath);

            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter(MovingParameter, AnimatorControllerParameterType.Bool);
            controller.AddParameter(DanceParameter, AnimatorControllerParameterType.Trigger);

            var sm = controller.layers[0].stateMachine;

            var idleState = sm.AddState("Idle", new Vector3(260f, 120f, 0f));
            idleState.motion = idle;
            sm.defaultState = idleState;

            var walkState = sm.AddState("Walk", new Vector3(520f, 120f, 0f));
            walkState.motion = walk;
            // The 14 fps clip plays at 30 sprites/s (1.2 s per two-step cycle), the rate the planted
            // foot matches at _moveSpeed. Entering a quarter in starts on the passing pose, not the
            // widest stride, so starting to walk doesn't snap the legs open.
            walkState.speed = 30f / 14f;
            walkState.cycleOffset = 0.26f;

            var danceState = sm.AddState("Dance", new Vector3(390f, 300f, 0f));
            danceState.motion = dance;

            var idleToWalk = idleState.AddTransition(walkState);
            idleToWalk.hasExitTime = false;
            idleToWalk.duration = 0.05f;
            idleToWalk.AddCondition(AnimatorConditionMode.If, 0f, MovingParameter);

            var walkToIdle = walkState.AddTransition(idleState);
            walkToIdle.hasExitTime = false;
            walkToIdle.duration = 0.05f;
            walkToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, MovingParameter);

            var anyToDance = sm.AddAnyStateTransition(danceState);
            anyToDance.hasExitTime = false;
            anyToDance.duration = 0.05f;
            anyToDance.AddCondition(AnimatorConditionMode.If, 0f, DanceParameter);

            var danceToIdle = danceState.AddTransition(idleState);
            danceToIdle.hasExitTime = true;
            danceToIdle.exitTime = 1f;
            danceToIdle.duration = 0.05f;

            EditorUtility.SetDirty(controller);
            return controller;
        }
    }
}
