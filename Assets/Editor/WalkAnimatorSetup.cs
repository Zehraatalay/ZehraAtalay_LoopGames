using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class WalkAnimatorSetup
{
    private const string AssetFolder = "Assets/CharacterWalk";
    private const float Duration = 0.36f;
    private static readonly float[] Bounce = { 0f, 0.085f, 0f, 0.085f, 0f };
    private static readonly float[] LeftStride = { 0.08f, 0f, -0.08f, 0f, 0.08f };
    private static readonly float[] RightStride = { -0.08f, 0f, 0.08f, 0f, -0.08f };
    private static readonly float[] LeftLift = { 0f, 0.145f, 0f, 0.085f, 0f };
    private static readonly float[] RightLift = { 0f, 0.085f, 0f, 0.145f, 0f };
    private static readonly float[] Rest = { 0f, 0f };
    private static readonly float[] NeutralScale = { 1f, 1f };
    private static readonly float[] WidthScale = { 1.025f, 1.002f, 0.97f, 0.945f, 0.96f, 0.985f, 1.015f, 1.045f, 1.025f };
    private static readonly float[] HeightScale = { 0.975f, 1.015f, 1.075f, 1.105f, 1.09f, 1.04f, 0.99f, 0.955f, 0.975f };

    [MenuItem("Tools/Character Walk/Create Animator from Selection")]
    private static void CreateAnimatorFromSelection()
    {
        CreateAnimator(Selection.activeTransform);
    }

    [MenuItem("GameObject/Character Walk/Create Animator", false, 10)]
    private static void CreateAnimatorFromGameObject(MenuCommand command)
    {
        GameObject selected = command.context as GameObject;
        CreateAnimator(selected != null ? selected.transform : Selection.activeTransform);
    }

    [MenuItem("Tools/Character Walk/Add Body Stretch")]
    private static void AddBodyStretch()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || AnimationMode.InAnimationMode())
        {
            Debug.LogWarning("Stop Play Mode or Animation Preview before adding body stretch.");
            return;
        }

        Transform root = Selection.activeTransform;
        Animator animator = root == null ? null : root.GetComponent<Animator>();
        Transform body = root == null ? null : root.Find("Body");
        var controller = animator == null ? null : animator.runtimeAnimatorController as AnimatorController;
        if (body == null || controller == null || controller.layers.Length == 0)
        {
            Debug.LogError("Select WalkVisual with its Body child and CharacterWalk controller.");
            return;
        }

        AnimationClip idle = null;
        AnimationClip walk = null;
        foreach (ChildAnimatorState child in controller.layers[0].stateMachine.states)
        {
            if (child.state.name == "Idle")
                idle = child.state.motion as AnimationClip;
            if (child.state.name == "Walk")
                walk = child.state.motion as AnimationClip;
        }

        if (idle == null || walk == null || idle == walk || idle.length <= 0f || walk.length <= 0f)
        {
            Debug.LogError("The controller needs distinct Idle and Walk clips before adding body stretch.");
            return;
        }

        Undo.RegisterCompleteObjectUndo(new Object[] { idle, walk }, "Add Body Stretch");
        AddBodyScaleCurves(idle, body, false);
        AddBodyScaleCurves(walk, body, true);
        EditorUtility.SetDirty(idle);
        EditorUtility.SetDirty(walk);
        AssetDatabase.SaveAssets();
        Debug.Log("Body stretch added to the existing Walk clip.", body);
    }

    private static void CreateAnimator(Transform root)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        Transform body = root == null ? null : root.Find("Body");
        Transform left = root == null ? null : root.Find("left_leg");
        Transform right = root == null ? null : root.Find("right_leg");
        if (body == null || left == null || right == null)
        {
            Debug.LogError("Select WalkVisual with three direct children: Body, left_leg and right_leg.");
            return;
        }

        if (!AssetDatabase.IsValidFolder(AssetFolder))
            AssetDatabase.CreateFolder("Assets", "CharacterWalk");

        AnimationClip idle = CreateClip(body, left, right, false);
        AnimationClip walk = CreateClip(body, left, right, true);
        var controller = AnimatorController.CreateAnimatorControllerAtPath(
            AssetDatabase.GenerateUniqueAssetPath(AssetFolder + "/CharacterWalk.controller"));
        controller.AddParameter("Walking", AnimatorControllerParameterType.Bool);
        controller.AddParameter(new AnimatorControllerParameter
        {
            name = "WalkRate",
            type = AnimatorControllerParameterType.Float,
            defaultFloat = 1f
        });

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState idleState = machine.AddState("Idle");
        AnimatorState walkState = machine.AddState("Walk");
        idleState.motion = idle;
        walkState.motion = walk;
        walkState.speedParameter = "WalkRate";
        walkState.speedParameterActive = true;
        machine.defaultState = idleState;

        AddTransition(idleState, walkState, AnimatorConditionMode.If);
        AddTransition(walkState, idleState, AnimatorConditionMode.IfNot);

        Animator animator = root.GetComponent<Animator>();
        if (animator == null)
            animator = Undo.AddComponent<Animator>(root.gameObject);

        Undo.RecordObject(animator, "Assign Walk Animator");
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(machine);
        EditorUtility.SetDirty(idleState);
        EditorUtility.SetDirty(walkState);
        AssetDatabase.SaveAssets();
        EditorGUIUtility.PingObject(controller);
    }

    private static AnimationClip CreateClip(Transform body, Transform left, Transform right, bool walking)
    {
        string name = walking ? "Walk" : "Idle";
        var clip = new AnimationClip { name = name, frameRate = 60f };
        AddCurve(clip, body, 'y', walking ? Bounce : Rest);
        AddCurve(clip, left, 'x', walking ? LeftStride : Rest);
        AddCurve(clip, left, 'y', walking ? LeftLift : Rest);
        AddCurve(clip, right, 'x', walking ? RightStride : Rest);
        AddCurve(clip, right, 'y', walking ? RightLift : Rest);
        AddBodyScaleCurves(clip, body, walking);
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, AssetDatabase.GenerateUniqueAssetPath(AssetFolder + "/" + name + ".anim"));
        return clip;
    }

    private static void AddCurve(AnimationClip clip, Transform target, char axis, float[] offsets)
    {
        float rest = axis == 'x' ? target.localPosition.x : target.localPosition.y;
        var keys = new Keyframe[offsets.Length];
        for (int i = 0; i < offsets.Length; i++)
            keys[i] = new Keyframe(Duration * i / (offsets.Length - 1), rest + offsets[i]);

        var curve = new AnimationCurve(keys);
        for (int i = 0; i < keys.Length; i++)
            curve.SmoothTangents(i, 0f);

        var binding = EditorCurveBinding.FloatCurve(target.name, typeof(Transform), "m_LocalPosition." + axis);
        AnimationUtility.SetEditorCurve(clip, binding, curve);
    }

    private static void AddBodyScaleCurves(AnimationClip clip, Transform body, bool walking)
    {
        float duration = clip.length;
        AddScaleCurve(clip, body, 'x', body.localScale.x, walking ? WidthScale : NeutralScale, duration);
        AddScaleCurve(clip, body, 'y', body.localScale.y, walking ? HeightScale : NeutralScale, duration);
    }

    private static void AddScaleCurve(AnimationClip clip, Transform body, char axis,
        float rest, float[] factors, float duration)
    {
        var keys = new Keyframe[factors.Length];
        int intervals = factors.Length - 1;
        float timeStep = duration / intervals;
        for (int i = 0; i < keys.Length; i++)
        {
            // Use the same slope on both sides of the loop seam.
            int current = i % intervals;
            float incoming = factors[current] - factors[(current + intervals - 1) % intervals];
            float outgoing = factors[(current + 1) % intervals] - factors[current];
            float tangent = incoming * outgoing > 0f
                ? (2f * incoming * outgoing / (incoming + outgoing)) * rest / timeStep
                : 0f;
            keys[i] = new Keyframe(duration * i / intervals, rest * factors[i], tangent, tangent);
        }

        var binding = EditorCurveBinding.FloatCurve(body.name, typeof(Transform), "m_LocalScale." + axis);
        AnimationUtility.SetEditorCurve(clip, binding, new AnimationCurve(keys));
    }

    private static void AddTransition(AnimatorState from, AnimatorState to, AnimatorConditionMode condition)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = false;
        transition.hasFixedDuration = true;
        transition.duration = 0.08f;
        transition.AddCondition(condition, 0f, "Walking");
        EditorUtility.SetDirty(transition);
    }
}
