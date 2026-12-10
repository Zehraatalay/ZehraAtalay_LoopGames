using UnityEngine;

public readonly struct SwordPose
    {
        public readonly Sprite Sprite;
        public readonly Material Material;
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;
        public readonly Vector3 Scale;
        public readonly Color Color;
        public readonly int SortingLayerId;
        public readonly int SortingOrder;

        public SwordPose(SpriteRenderer renderer)
        {
            Transform pose = renderer.transform;
            Sprite = renderer.sprite;
            Material = renderer.sharedMaterial;
            Position = pose.position;
            Rotation = pose.rotation;
            Scale = pose.lossyScale;
            Color = renderer.color;
            SortingLayerId = renderer.sortingLayerID;
            SortingOrder = renderer.sortingOrder;
        }
    }

        public readonly struct SwordClash
    {
        public readonly SwordPose First;
        public readonly SwordPose Second;
        public readonly Vector2 Point;
        public readonly Vector2 FirstDirection;

        public SwordClash(
            SwordPose first,
            SwordPose second,
            Vector2 point,
            Vector2 firstDirection)
        {
            First = first;
            Second = second;
            Point = point;
            FirstDirection = firstDirection;
        }
    }