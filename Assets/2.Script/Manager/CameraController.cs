using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

//keeps the orthographic view on the work: middle drag pans, right drag tilts and
//turns, the wheel zooms, R restores the default angle, and a focus request frames
//the house the player just connected or a house that spawned outside the view

public class CameraController : MonoBehaviour
{
    [SerializeField] private GridManager gridManager;
    [SerializeField] private HouseSpawner houseSpawner;
    [SerializeField] private PathFinder pathFinder;
    [SerializeField] private GameController gameController;
    [SerializeField] private Camera targetCamera;

    [SerializeField] private float minOrthographicSize = 4f;
    [SerializeField] private float maxOrthographicSize = 30f;
    [SerializeField] private float zoomFactorPerStep = 1.15f;
    [SerializeField] private float panSensitivity = 1f;
    [SerializeField] private float focusDurationSeconds = 0.45f;
    [SerializeField] private float manualPanCooldownSeconds = 1.5f;
    [SerializeField] private float viewportMargin = 0.5f;
    [SerializeField] private float boundsPadding = 1f;

    //1478 is the design note's raw value; NormalizeAngleDegrees wraps it to 38 degrees
    [SerializeField] private float defaultPitchDegrees = 1478f;
    [SerializeField] private float defaultYawDegrees = 0f;
    [SerializeField] private float minPitchDegrees = 20f;
    [SerializeField] private float maxPitchDegrees = 90f;
    [SerializeField] private float minYawDegrees = -180f;
    [SerializeField] private float maxYawDegrees = 180f;
    [SerializeField] private float yawDegreesPerPixel = 0.25f;
    [SerializeField] private float pitchDegreesPerPixel = 0.12f;

    //named cachedCamera instead of camera so it cannot shadow the inherited member
    private Camera cachedCamera;

    //the eye height never changes, so the pose is stored as angle plus a ground aim
    //point instead of a position: those three values rebuild the exact same view
    private float cameraHeight;
    private float pitchDegrees;
    private float yawDegrees;
    private Vector3 groundAim;

    private bool hasFocus;
    private float focusElapsed;
    private float focusDuration;
    private Vector3 focusStartGround;
    private Vector3 focusEndGround;
    private float focusStartSize;
    private float focusEndSize;

    private float lastManualPanTime;

    private void Awake()
    {
        //0f is a valid clock reading, so "never moved the camera" has to be -infinity; a
        //seeded 0 would make the first off-screen spawn wait out a cooldown that never began
        lastManualPanTime = float.NegativeInfinity;

        cachedCamera = targetCamera != null ? targetCamera : GetComponent<Camera>();

        //one warning for the whole session: the disabled component below is the only
        //thing that reports the failure after this line
        if (cachedCamera == null)
        {
            Debug.LogWarning("CameraController has no camera: assign targetCamera, or put this component on the camera object.", this);
            enabled = false;
            return;
        }

        //an Inspector edit can invert a range, so the swap comes before the clamps and
        //every later read of these four values is already valid
        if (maxPitchDegrees < minPitchDegrees)
        {
            float swap = minPitchDegrees;
            minPitchDegrees = maxPitchDegrees;
            maxPitchDegrees = swap;
        }

        //pitch is measured up from the horizontal, so 90 is straight down and the
        //ceiling beyond that would aim the camera at the sky
        maxPitchDegrees = Mathf.Clamp(maxPitchDegrees, 1f, 90f);

        //zero pitch puts sin(pitch) at zero, and the ground offset divides by it
        minPitchDegrees = Mathf.Clamp(minPitchDegrees, 1f, maxPitchDegrees);

        //yaw wraps through a full turn, so its only real limit is a half turn either way
        if (maxYawDegrees < minYawDegrees)
        {
            float swap = minYawDegrees;
            minYawDegrees = maxYawDegrees;
            maxYawDegrees = swap;
        }

        minYawDegrees = Mathf.Clamp(minYawDegrees, -180f, 180f);
        maxYawDegrees = Mathf.Clamp(maxYawDegrees, minYawDegrees, 180f);

        //the eye height is read once and never written back, so the pose below can be
        //stated as an angle plus a ground point instead of a position
        cameraHeight = cachedCamera.transform.position.y;

        //a camera on the ground plane has no height to walk back from the aim point,
        //and turning off the component would leave the view frozen instead
        if (cameraHeight <= 0f)
            Debug.LogWarning("CameraController sees the camera at or below ground level: raise it above y = 0.", this);

        //the aim point is whatever the authored view already looks at; if the centre ray
        //misses the ground the camera's own footprint is the closest honest guess
        if (!TryGetGroundAim(out groundAim))
            groundAim = new Vector3(cachedCamera.transform.position.x, 0f, cachedCamera.transform.position.z);

        //the default pitch is a design constant that can sit past a full turn, so it
        //takes the same wrap as a player drag
        pitchDegrees = NormalizeAngleDegrees(defaultPitchDegrees, minPitchDegrees, maxPitchDegrees);
        yawDegrees = NormalizeAngleDegrees(defaultYawDegrees, minYawDegrees, maxYawDegrees);

        ApplyPose();
    }

    //wraps a raw angle into the -180 to 180 range and then holds it inside the
    //configured range; a range that already spans a full turn leaves the wrapped
    //value free to rotate
    private float NormalizeAngleDegrees(float raw, float min, float max)
    {
        float wrapped = raw % 360f;

        if (wrapped < 0f) wrapped += 360f;

        if (wrapped > 180f) wrapped -= 360f;

        //min == max is a deliberate lock to one angle, and the clamp below honours it
        if (max - min < 360f) return Mathf.Clamp(wrapped, min, max);

        return wrapped;
    }

    //only asked at Awake: casting the centre ray every frame would feed the pose back
    //into itself, since ApplyPose is what writes the camera that the ray comes from
    private bool TryGetGroundAim(out Vector3 aim)
    {
        Plane ground = new Plane(Vector3.up, Vector3.zero);
        Ray centerRay = cachedCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (!ground.Raycast(centerRay, out float enter))
        {
            aim = Vector3.zero;
            return false;
        }

        aim = centerRay.GetPoint(enter);
        aim.y = 0f;
        return true;
    }

    //the only writer of the camera rotation and of the x/z of its position: pitch, yaw
    //and the ground aim rebuild the whole pose, and y stays the height read at Awake
    private void ApplyPose()
    {
        float pitchRadians = pitchDegrees * Mathf.Deg2Rad;
        float yawRadians = yawDegrees * Mathf.Deg2Rad;

        float sinPitch = Mathf.Sin(pitchRadians);
        float cosPitch = Mathf.Cos(pitchRadians);
        float sinYaw = Mathf.Sin(yawRadians);
        float cosYaw = Mathf.Cos(yawRadians);

        //forward points from the eye toward the ground point, so its y is negative for
        //any pitch above the horizon
        Vector3 forward = new Vector3(sinYaw * cosPitch, -sinPitch, cosYaw * cosPitch);

        //the eye sits this far back along the view ray; the ray's vertical leg is the
        //camera height, which makes sin(pitch) the dividing fact
        float distance = cameraHeight / sinPitch;

        Transform cameraTransform = cachedCamera.transform;
        cameraTransform.rotation = Quaternion.Euler(pitchDegrees, yawDegrees, 0f);

        Vector3 position = cameraTransform.position;
        position.x = groundAim.x - forward.x * distance;
        position.z = groundAim.z - forward.z * distance;
        cameraTransform.position = position;
    }

    //the view turns with the drag: a pull right raises the yaw, a pull down lowers the
    //pitch toward the 20 degree limit (eye toward the horizon) and a pull up raises the
    //pitch toward the 90 degree limit (eye toward straight down)
    private void RotateBy(Vector2 deltaPixels)
    {
        yawDegrees = NormalizeAngleDegrees(
            yawDegrees + deltaPixels.x * yawDegreesPerPixel,
            minYawDegrees,
            maxYawDegrees);

        pitchDegrees = NormalizeAngleDegrees(
            pitchDegrees + deltaPixels.y * pitchDegreesPerPixel,
            minPitchDegrees,
            maxPitchDegrees);

        ApplyPose();
    }

    void OnEnable()
    {
        //Awake disables the component when it has no camera, but a manual re-enable in
        //the Inspector would subscribe handlers that dereference it
        if (cachedCamera == null) return;

        if (gameController != null)
            gameController.HaveConnectHouse += OnHouseConnected;

        if (houseSpawner != null)
            houseSpawner.HouseSpawned += OnHouseSpawned;
    }

    void OnDisable()
    {
        if (gameController != null)
            gameController.HaveConnectHouse -= OnHouseConnected;

        if (houseSpawner != null)
            houseSpawner.HouseSpawned -= OnHouseSpawned;
    }

    private void Update()
    {
        if (cachedCamera == null) return;

        //read once per frame; no device means no input, but the focus timer keeps
        //running so a request queued before the device dropped still completes
        Mouse mouse = Mouse.current;

        bool isLeftHeld = false;

        if (mouse != null)
            isLeftHeld = mouse.leftButton.isPressed;

        //its own device check: the reset is a keyboard action and must still run when
        //no mouse is attached. It lands ahead of the drag blocks so a pull started on
        //the same frame adds to the restored default instead of fighting it
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            hasFocus = false;

            pitchDegrees = NormalizeAngleDegrees(defaultPitchDegrees, minPitchDegrees, maxPitchDegrees);
            yawDegrees = NormalizeAngleDegrees(defaultYawDegrees, minYawDegrees, maxYawDegrees);

            lastManualPanTime = Time.time;

            ApplyPose();
        }

        if (mouse != null)
        {
            //manual input wins over an in-flight focus, and the cancel lands before
            //the focus step so the same frame cannot move the camera twice
            if (mouse.rightButton.isPressed)
            {
                hasFocus = false;

                RotateBy(mouse.delta.ReadValue());
                lastManualPanTime = Time.time;
            }

            //after the rotation, so the pixel-to-world ratio uses this frame's pitch
            //rather than the one the drag started with
            if (mouse.middleButton.isPressed)
            {
                hasFocus = false;

                Pan(mouse.delta.ReadValue());
                lastManualPanTime = Time.time;
            }

            float scrollY = mouse.scroll.ReadValue().y;

            if (scrollY != 0f)
            {
                Zoom(scrollY);
                hasFocus = false;
                lastManualPanTime = Time.time;
            }
        }

        //a connection lands while the player still holds the paint button, because
        //RoadBuilder writes one cell per isPressed frame; moving the camera inside
        //that frame would drag the raycast across a streak of tiles, so the request
        //keeps its slot and plays after the release. The right button no longer holds
        //the request back: it only turns the view, and the raycast is unaffected
        if (!hasFocus || isLeftHeld) return;

        focusElapsed += Time.deltaTime;

        //a zero duration is legal from the Inspector, and dividing by it would push
        //NaN through SmoothStep into the transform, where Unity rejects the value
        float t = focusDuration > 0f
            ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(focusElapsed / focusDuration))
            : 1f;

        groundAim = new Vector3(
            Mathf.Lerp(focusStartGround.x, focusEndGround.x, t),
            0f,
            Mathf.Lerp(focusStartGround.z, focusEndGround.z, t));

        cachedCamera.orthographicSize = Mathf.Lerp(focusStartSize, focusEndSize, t);

        ApplyPose();

        if (t < 1f) return;

        //snap, so lerp rounding never leaves the view a hair off the requested frame
        hasFocus = false;
        groundAim = focusEndGround;
        cachedCamera.orthographicSize = focusEndSize;
        ApplyPose();
    }

    private void OnHouseConnected(House house)
    {
        if (cachedCamera == null) return;

        if (house == null || gridManager == null) return;

        if (!TryBuildConnectionBounds(house, out Vector3 center, out float halfX, out float halfZ))
            return;

        //the frame has to fit the footprint as the camera sees it, not as the ground
        //lays it out: yaw rotates the two half extents into a screen width and a
        //ground depth, and the tilt foreshortens that depth by sin(pitch). At pitch 90
        //and yaw 0 this reduces to Max(halfZ, halfX / aspect), the old top-down fit
        float pitchRadians = pitchDegrees * Mathf.Deg2Rad;
        float yawRadians = yawDegrees * Mathf.Deg2Rad;

        float sinPitch = Mathf.Sin(pitchRadians);
        float sinYaw = Mathf.Abs(Mathf.Sin(yawRadians));
        float cosYaw = Mathf.Abs(Mathf.Cos(yawRadians));

        float requiredWidth = halfX * cosYaw + halfZ * sinYaw;
        float requiredDepth = (halfX * sinYaw + halfZ * cosYaw) * sinPitch;

        float requiredSize = Mathf.Max(requiredDepth, requiredWidth / cachedCamera.aspect);

        //never smaller than the current size: framing a short route must not zoom in
        //on the player who is already looking at a wider map
        float targetSize = Mathf.Clamp(
            Mathf.Max(cachedCamera.orthographicSize, requiredSize),
            minOrthographicSize,
            maxOrthographicSize);

        RequestFocus(center, targetSize);
    }

    private void OnHouseSpawned(House house)
    {
        if (cachedCamera == null) return;

        if (house == null || gridManager == null) return;

        if (Time.time - lastManualPanTime < manualPanCooldownSeconds) return;

        Vector3 worldPos = house.FootprintCenterWorld;

        if (!IsOutsideViewport(worldPos)) return;

        RequestFocus(worldPos, cachedCamera.orthographicSize);
    }

    //bounds of the road that made the connection: the shortest path to any reachable
    //house, or the house cell and its adjacent road when nothing is reachable yet
    private bool TryBuildConnectionBounds(House house, out Vector3 center, out float halfX, out float halfZ)
    {
        center = Vector3.zero;
        halfX = 0f;
        halfZ = 0f;

        if (house == null || gridManager == null) return false;

        //the frame starts at the whole footprint, so a wide house is not cropped to
        //the corner cell its anchor happens to be
        Vector3 houseWorld = house.FootprintCenterWorld;

        Vector3 min = houseWorld;
        Vector3 max = houseWorld;

        foreach (Vector2Int cell in house.Footprint)
        {
            Vector3 cellWorld = gridManager.GridToWorld(cell);
            min = Vector3.Min(min, cellWorld);
            max = Vector3.Max(max, cellWorld);
        }

        List<Vector2Int> shortestPath = null;

        if (pathFinder != null && houseSpawner != null)
        {
            foreach (House candidate in houseSpawner.SpawnedHouses)
            {
                if (candidate == null || candidate == house) continue;

                List<Vector2Int> path = pathFinder.FindPath(house, candidate);

                //an empty list is the pathfinder's "no route", not a route of length zero
                if (path == null || path.Count == 0) continue;

                if (shortestPath == null || path.Count < shortestPath.Count)
                    shortestPath = path;
            }
        }

        if (shortestPath != null)
        {
            foreach (Vector2Int cell in shortestPath)
            {
                Vector3 cellWorld = gridManager.GridToWorld(cell);
                min = Vector3.Min(min, cellWorld);
                max = Vector3.Max(max, cellWorld);
            }
        }
        else
        {
            //nothing reachable yet, and the first road on the map joins a single house:
            //the adjacent road is the only part of the connection that exists, and it
            //may touch any cell of the rectangle
            foreach (Vector2Int borderCell in house.BorderCells)
            {
                foreach (Vector2Int neighbor in gridManager.GetNeighbor4(borderCell))
                {
                    if (house.ContainsCell(neighbor)) continue;

                    CellData cell = gridManager.GetCell(neighbor);
                    if (cell == null || cell.type != CellType.Road) continue;

                    Vector3 cellWorld = gridManager.GridToWorld(neighbor);
                    min = Vector3.Min(min, cellWorld);
                    max = Vector3.Max(max, cellWorld);
                }
            }
        }

        center = (min + max) * 0.5f;
        halfX = (max.x - min.x) * 0.5f + boundsPadding;
        halfZ = (max.z - min.z) * 0.5f + boundsPadding;
        return true;
    }

    private bool IsOutsideViewport(Vector3 worldPos)
    {
        Vector3 viewportPos = cachedCamera.WorldToViewportPoint(worldPos);

        //behind the camera plane, which an orthographic view should never produce
        if (viewportPos.z <= 0f) return true;

        //a viewport height spans 2 * orthographicSize world units, so a world-space
        //margin is that fraction of the height, and the width fraction follows the
        //aspect; a zero size turns the inset infinite and fails closed to "outside".
        //A tilted camera shows more ground per viewport unit along the view direction,
        //so the same world margin covers less of the screen and the inset shrinks
        //with sin(pitch)
        float sinPitch = Mathf.Sin(pitchDegrees * Mathf.Deg2Rad);
        float insetY = viewportMargin * sinPitch / (2f * cachedCamera.orthographicSize);
        float insetX = insetY / cachedCamera.aspect;

        return viewportPos.x < insetX || viewportPos.x > 1f - insetX ||
               viewportPos.y < insetY || viewportPos.y > 1f - insetY;
    }

    //always re-captures the start from the live pose, so an overwritten request
    //continues out of wherever the camera is looking instead of snapping to the old
    //start
    private void RequestFocus(Vector3 center, float targetSize)
    {
        focusStartGround = groundAim;
        focusEndGround = new Vector3(center.x, 0f, center.z);
        focusStartSize = cachedCamera.orthographicSize;
        focusEndSize = Mathf.Clamp(targetSize, minOrthographicSize, maxOrthographicSize);

        //already framed: a timer here would hold input off for a move with nothing to
        //move, so the slot is cleared and the camera stays free
        if (focusEndGround == focusStartGround && Mathf.Approximately(focusEndSize, focusStartSize))
        {
            hasFocus = false;
            return;
        }

        focusDuration = Mathf.Max(0f, focusDurationSeconds);
        hasFocus = true;
        focusElapsed = 0f;
    }

    //the ground follows the cursor: a drag right walks the view left along the camera's
    //own right axis, and a drag down walks the view toward the top of the screen. That
    //second axis is tilted in view, so one vertical pixel covers 1 / sin(pitch) times the
    //ground a horizontal pixel covers, and dividing by sin(pitch) takes that back out to
    //keep the ground under the cursor moving at the same rate as the cursor
    private void Pan(Vector2 deltaPixels)
    {
        if (Screen.height <= 0) return;

        //one viewport height is 2 * orthographicSize world units, so the pixel delta
        //converts through that ratio at the current zoom level
        float unitsPerPixel = 2f * cachedCamera.orthographicSize / Screen.height;

        float pitchRadians = pitchDegrees * Mathf.Deg2Rad;
        float yawRadians = yawDegrees * Mathf.Deg2Rad;

        float sinYaw = Mathf.Sin(yawRadians);
        float cosYaw = Mathf.Cos(yawRadians);

        Vector3 right = new Vector3(cosYaw, 0f, -sinYaw);
        Vector3 towardViewTop = new Vector3(sinYaw, 0f, cosYaw);

        float alongRight = -deltaPixels.x * panSensitivity * unitsPerPixel;
        float alongViewTop = -deltaPixels.y * panSensitivity * unitsPerPixel;

        groundAim += right * alongRight + towardViewTop * (alongViewTop / Mathf.Sin(pitchRadians));

        ApplyPose();
    }

    private void Zoom(float scrollY)
    {
        //a notch is 120 on Windows and 1 elsewhere; clamping the raw value makes one
        //notch exactly one step on both instead of 120 steps where the device differs
        float steps = Mathf.Clamp(scrollY, -1f, 1f);

        float size = cachedCamera.orthographicSize * Mathf.Pow(zoomFactorPerStep, -steps);
        cachedCamera.orthographicSize = Mathf.Clamp(size, minOrthographicSize, maxOrthographicSize);
    }
}
