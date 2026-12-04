using UnityEngine;

public interface IBoxVolume
{
    Vector3 Size { get; }
    Vector3 LocalOffset { get; }
    Transform transform { get; }
}