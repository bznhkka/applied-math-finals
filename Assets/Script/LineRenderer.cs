
using UnityEngine;

public class Linerender_ : MonoBehaviour
{
    [Header("Boxes (assign in Inspector)")]
    public BoxRender3D boxOne;
    public BoxRender3D boxTwo;

    [Header("Player and Floor")]
    public BoxRender3D playerBox;
    public BoxRender3D floor;

    [Header("Wireframe Settings")]
    public Material material;

    [Header("Box Collision Resolution")]
    [Range(0f, 1f)]
    public float separationStrength = 1f;

    public bool splitPush = true;

    [Header("Floor Collision")]
    [Min(0f)]
    public float contactSkin = 0.001f;

    [Min(0f)]
    public float groundSnapDistance = 0.08f;

    [Header("Debug")]
    [SerializeField] private bool logCollisions = true;

    private bool lastBoxCollisionState;
    private bool lastFloorCollisionState;

    private bool hasPreviousFloorGap;
    private float previousFloorGap;

    private BoxRender3D PlayerVolume
    {
        get
        {
            return playerBox != null ? playerBox : boxTwo;
        }
    }

    private void LateUpdate()
    {
        ResolveCollision();
    }

    private void OnRenderObject()
    {
        Camera currentCamera = Camera.current;

        if (currentCamera == null)
            return;

        DrawLine(currentCamera);
    }

    private void OnDrawGizmos()
    {
        if (boxOne != null)
            DrawGizmoBox(boxOne, Color.green);

        if (boxTwo != null)
            DrawGizmoBox(boxTwo, Color.cyan);

        if (floor != null)
            DrawGizmoBox(floor, Color.yellow);
    }

    private Vector3 GetCenter(IBoxVolume box)
    {
        return box.transform.position + box.LocalOffset;
    }

    private Vector3[] GetCorners(IBoxVolume box)
    {
        Vector3 half = box.Size * 0.5f;
        Vector3 center = GetCenter(box);
        Quaternion rotation = box.transform.rotation;

        Vector3[] corners = new Vector3[8];

        for (int i = 0; i < 8; i++)
        {
            Vector3 localCorner = new Vector3(
                (i & 1) == 0 ? -half.x : half.x,
                (i & 2) == 0 ? -half.y : half.y,
                (i & 4) == 0 ? -half.z : half.z
            );

            corners[i] = center + rotation * localCorner;
        }

        return corners;
    }

    public void DrawLine(Camera currentCamera)
    {
        if (material == null || currentCamera == null)
            return;

        if (!material.SetPass(0))
            return;

        GL.PushMatrix();

        try
        {
            GL.LoadProjectionMatrix(currentCamera.projectionMatrix);
            GL.modelview = currentCamera.worldToCameraMatrix;

            GL.Begin(GL.LINES);

            try
            {
                if (boxOne != null)
                    DrawWireBox(boxOne, Color.green);

                if (boxTwo != null)
                    DrawWireBox(boxTwo, Color.cyan);

                if (floor != null)
                    DrawWireBox(floor, Color.yellow);
            }
            finally
            {
                GL.End();
            }
        }
        finally
        {
            GL.PopMatrix();
        }
    }

    private void DrawWireBox(IBoxVolume box, Color color)
    {
        Vector3[] corners = GetCorners(box);

        GL.Color(color);

        for (int i = 0; i < 8; i++)
        {
            if ((i & 1) == 0)
            {
                GL.Vertex(corners[i]);
                GL.Vertex(corners[i ^ 1]);
            }

            if ((i & 2) == 0)
            {
                GL.Vertex(corners[i]);
                GL.Vertex(corners[i ^ 2]);
            }

            if ((i & 4) == 0)
            {
                GL.Vertex(corners[i]);
                GL.Vertex(corners[i ^ 4]);
            }
        }
    }

    private void DrawGizmoBox(IBoxVolume box, Color color)
    {
        Vector3[] corners = GetCorners(box);

        Gizmos.color = color;

        for (int i = 0; i < 8; i++)
        {
            if ((i & 1) == 0)
                Gizmos.DrawLine(corners[i], corners[i ^ 1]);

            if ((i & 2) == 0)
                Gizmos.DrawLine(corners[i], corners[i ^ 2]);

            if ((i & 4) == 0)
                Gizmos.DrawLine(corners[i], corners[i ^ 4]);
        }
    }

    public bool CheckCollision(IBoxVolume a, IBoxVolume b)
    {
        return ComputeMTV(a, b, out _);
    }

    public bool ComputeMTV(
        IBoxVolume a,
        IBoxVolume b,
        out Vector3 mtv
    )
    {
        mtv = Vector3.zero;

        if (a == null || b == null)
            return false;

        Vector3 centerA = GetCenter(a);
        Vector3 centerB = GetCenter(b);

        Vector3 halfA = a.Size * 0.5f;
        Vector3 halfB = b.Size * 0.5f;

        Vector3[] axesA =
        {
            a.transform.right,
            a.transform.up,
            a.transform.forward
        };

        Vector3[] axesB =
        {
            b.transform.right,
            b.transform.up,
            b.transform.forward
        };

        Vector3[] axes = new Vector3[15];

        int index = 0;

        for (int i = 0; i < 3; i++)
            axes[index++] = axesA[i];

        for (int i = 0; i < 3; i++)
            axes[index++] = axesB[i];

        for (int i = 0; i < 3; i++)
        {
            for (int j = 0; j < 3; j++)
            {
                axes[index++] = Vector3.Cross(
                    axesA[i],
                    axesB[j]
                );
            }
        }

        Vector3 centerDifference = centerB - centerA;

        float minimumOverlap = float.MaxValue;
        Vector3 minimumAxis = Vector3.zero;

        for (int i = 0; i < axes.Length; i++)
        {
            Vector3 axis = axes[i];

            if (axis.sqrMagnitude < 0.000001f)
                continue;

            axis.Normalize();

            float radiusA =
                Mathf.Abs(Vector3.Dot(axesA[0], axis)) * halfA.x +
                Mathf.Abs(Vector3.Dot(axesA[1], axis)) * halfA.y +
                Mathf.Abs(Vector3.Dot(axesA[2], axis)) * halfA.z;

            float radiusB =
                Mathf.Abs(Vector3.Dot(axesB[0], axis)) * halfB.x +
                Mathf.Abs(Vector3.Dot(axesB[1], axis)) * halfB.y +
                Mathf.Abs(Vector3.Dot(axesB[2], axis)) * halfB.z;

            float distance = Vector3.Dot(centerDifference, axis);

            float overlap =
                radiusA + radiusB - Mathf.Abs(distance);

            if (overlap <= 0f)
                return false;

            if (overlap < minimumOverlap)
            {
                minimumOverlap = overlap;

                minimumAxis =
                    distance < 0f ? -axis : axis;
            }
        }

        mtv = minimumAxis * (
            minimumOverlap + Mathf.Max(0f, contactSkin)
        );

        return true;
    }

    public void ResolveCollision()
    {
        ResolveBoxCollision();
        ResolveFloorCollision();
    }

    private void ResolveBoxCollision()
    {
        if (boxOne == null || boxTwo == null)
            return;

        if (boxOne == floor || boxTwo == floor)
            return;

        bool colliding = CheckCollision(boxOne, boxTwo);

        if (colliding != lastBoxCollisionState)
        {
            if (logCollisions)
            {
                Debug.Log(
                    colliding
                    ? "Box Collision Detected"
                    : "Box Collision Ended"
                );
            }

            lastBoxCollisionState = colliding;
        }

        if (!colliding)
            return;

        if (!ComputeMTV(boxOne, boxTwo, out Vector3 mtv))
            return;

        float strength = Mathf.Clamp01(separationStrength);

        if (splitPush)
        {
            boxOne.transform.position -=
                mtv * (0.5f * strength);

            boxTwo.transform.position +=
                mtv * (0.5f * strength);
        }
        else
        {
            boxTwo.transform.position += mtv * strength;
        }
    }

    private float GetProjectedRadius(IBoxVolume box, Vector3 axis)
    {
        Vector3 half = box.Size * 0.5f;

        return
            Mathf.Abs(Vector3.Dot(box.transform.right, axis)) * half.x +
            Mathf.Abs(Vector3.Dot(box.transform.up, axis)) * half.y +
            Mathf.Abs(Vector3.Dot(box.transform.forward, axis)) * half.z;
    }

    private bool HasFloorFootprintOverlap(IBoxVolume player)
    {
        Vector3 offset = GetCenter(player) - GetCenter(floor);

        Vector3 floorRight = floor.transform.right.normalized;
        Vector3 floorForward = floor.transform.forward.normalized;

        float playerRadiusX = GetProjectedRadius(player, floorRight);
        float playerRadiusZ = GetProjectedRadius(player, floorForward);

        bool overlapX =
            Mathf.Abs(Vector3.Dot(offset, floorRight)) <=
            floor.Size.x * 0.5f + playerRadiusX;

        bool overlapZ =
            Mathf.Abs(Vector3.Dot(offset, floorForward)) <=
            floor.Size.z * 0.5f + playerRadiusZ;

        return overlapX && overlapZ;
    }


    private void ResolveFloorCollision()
    {
        BoxRender3D player = PlayerVolume;

        if (player == null)
            return;

        if (floor == null)
        {
            UpdatePlayerGrounded(player, false);
            hasPreviousFloorGap = false;
            return;
        }

        if (!HasFloorFootprintOverlap(player))
        {
            UpdatePlayerGrounded(player, false);
            hasPreviousFloorGap = false;
            return;
        }

        Vector3 floorNormal = floor.transform.up.normalized;

        Vector3 floorCenter = GetCenter(floor);
        Vector3 playerCenter = GetCenter(player);

        float playerRadius = GetProjectedRadius(
            player,
            floorNormal
        );

        float floorTop =
            Vector3.Dot(floorCenter, floorNormal)
            + floor.Size.y * 0.5f;

        float playerBottom =
            Vector3.Dot(playerCenter, floorNormal)
            - playerRadius;

        float gap = playerBottom - floorTop;

        PlayerMovement3D movement =
            player.GetComponent<PlayerMovement3D>();

        float verticalSpeed = movement != null
            ? Vector3.Dot(movement.Velocity, floorNormal)
            : 0f;

        bool movingUp = verticalSpeed > 0.001f;

        bool crossedFloor =
            hasPreviousFloorGap &&
            previousFloorGap > 0f &&
            gap <= 0f &&
            !movingUp;

        float centerHeight =
            Vector3.Dot(playerCenter - floorCenter, floorNormal);

        bool withinSnapDistance =
            gap >= 0f && gap <= groundSnapDistance;

        bool penetratingFromAbove =
            gap < 0f && centerHeight >= 0f;

        bool shouldLand =
            !movingUp &&
            (withinSnapDistance ||
             penetratingFromAbove ||
             crossedFloor);

        if (!shouldLand)
        {
            UpdatePlayerGrounded(player, false);

            previousFloorGap = gap;
            hasPreviousFloorGap = true;

            return;
        }

        float correctionDistance = contactSkin - gap;

        player.transform.position +=
            floorNormal * correctionDistance;

        UpdatePlayerGrounded(player, true);

        previousFloorGap = contactSkin;
        hasPreviousFloorGap = true;
    }


    private void UpdatePlayerGrounded(
        BoxRender3D player,
        bool grounded
    )
    {
        if (grounded != lastFloorCollisionState)
        {
            if (logCollisions)
            {
                Debug.Log(
                    grounded
                    ? "Player Landed / Floor Collision Detected"
                    : "Player Left The Floor"
                );
            }

            lastFloorCollisionState = grounded;
        }

        PlayerMovement3D movement =
            player.GetComponent<PlayerMovement3D>();

        if (movement != null)
            movement.SetGrounded(grounded);
    }

    public bool CheckCollision(
        Vector3 centerA,
        Vector3 sizeA,
        Vector3 centerB,
        Vector3 sizeB
    )
    {
        Vector3 halfA = sizeA * 0.5f;
        Vector3 halfB = sizeB * 0.5f;

        return
            Mathf.Abs(centerA.x - centerB.x) <= halfA.x + halfB.x &&
            Mathf.Abs(centerA.y - centerB.y) <= halfA.y + halfB.y &&
            Mathf.Abs(centerA.z - centerB.z) <= halfA.z + halfB.z;
    }
}
