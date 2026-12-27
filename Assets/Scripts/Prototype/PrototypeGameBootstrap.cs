using UnityEngine;

/// <summary>
/// Self-contained first-playable prototype. Creates a simple Andhra-style highway,
/// a drivable bus, chase camera and touch/keyboard controls at runtime.
/// Uses built-in primitives only; no paid assets or packages required.
/// </summary>
public class PrototypeGameBootstrap : MonoBehaviour
{
    private Rigidbody busBody;
    private Transform bus;
    private Camera gameCamera;
    private float throttle;
    private float brake;
    private float steer;
    private float speedKmh;
    private bool headlights;
    private GUIStyle hudStyle;
    private GUIStyle buttonStyle;
    private readonly System.Collections.Generic.List<Transform> traffic = new System.Collections.Generic.List<Transform>();
    private readonly System.Collections.Generic.List<Light> lamps = new System.Collections.Generic.List<Light>();
    private readonly System.Collections.Generic.List<Transform> waitingPassengers = new System.Collections.Generic.List<Transform>();
    private readonly System.Collections.Generic.List<float> stopPositions = new System.Collections.Generic.List<float> { 38f, 205f, 372f };
    private int passengerCount;
    private int completedStops;
    private int moneyEarned;
    private bool boardRequested;
    private bool nearBusStop;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Launch()
    {
        if (FindObjectOfType<PrototypeGameBootstrap>() != null) return;
        new GameObject("AP Bus Simulator Prototype").AddComponent<PrototypeGameBootstrap>();
    }

    private void Start()
    {
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        BuildWorld();
        BuildBus();
        BuildCamera();
        BuildTrafficAndStop();
        BuildHeadlights();
    }

    private void BuildWorld()
    {
        RenderSettings.ambientLight = new Color(0.68f, 0.70f, 0.73f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.70f, 0.76f, 0.80f);
        RenderSettings.fogDensity = 0.0025f;

        CreatePrimitive("Ground", PrimitiveType.Plane, new Vector3(0, -0.15f, 250), new Vector3(18, 1, 55), new Color(0.22f, 0.42f, 0.20f));
        CreatePrimitive("Highway", PrimitiveType.Cube, new Vector3(0, -0.02f, 250), new Vector3(12, 0.12f, 520), new Color(0.16f, 0.17f, 0.18f));
        for (int z = -10; z < 520; z += 18)
        {
            CreatePrimitive("Road centre marking", PrimitiveType.Cube, new Vector3(0, 0.055f, z), new Vector3(0.16f, 0.025f, 8), new Color(0.92f, 0.88f, 0.62f));
            CreatePrimitive("Road edge", PrimitiveType.Cube, new Vector3(-5.75f, 0.055f, z), new Vector3(0.12f, 0.025f, 8), Color.white);
            CreatePrimitive("Road edge", PrimitiveType.Cube, new Vector3(5.75f, 0.055f, z), new Vector3(0.12f, 0.025f, 8), Color.white);
        }

        for (int z = 8; z < 520; z += 22)
        {
            CreateTree(new Vector3(-9f - (z % 3), 0, z));
            CreateTree(new Vector3(9f + (z % 4), 0, z + 8));
        }

        CreatePrimitive("Bus stop shelter", PrimitiveType.Cube, new Vector3(8, 1.6f, 38), new Vector3(3.2f, 0.18f, 5), new Color(0.12f, 0.25f, 0.42f));
        CreatePrimitive("Bus stop sign", PrimitiveType.Cube, new Vector3(6.2f, 1.2f, 38), new Vector3(0.12f, 2.4f, 0.12f), Color.gray);
        CreatePrimitive("Bus stop board", PrimitiveType.Cube, new Vector3(6.2f, 2.25f, 38), new Vector3(1.2f, 0.55f, 0.12f), new Color(0.9f, 0.65f, 0.08f));

        GameObject sun = new GameObject("Sun");
        Light light = sun.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.15f;
        sun.transform.rotation = Quaternion.Euler(48, -28, 0);
    }

    private void CreateTree(Vector3 position)
    {
        CreatePrimitive("Tree trunk", PrimitiveType.Cylinder, position + Vector3.up, new Vector3(0.28f, 1.1f, 0.28f), new Color(0.32f, 0.19f, 0.10f));
        CreatePrimitive("Tree canopy", PrimitiveType.Sphere, position + Vector3.up * 2.6f, new Vector3(1.7f, 2.0f, 1.7f), new Color(0.12f, 0.34f, 0.15f));
    }

    private GameObject CreatePrimitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, Color colour)
    {
        GameObject item = GameObject.CreatePrimitive(type);
        item.name = name;
        item.transform.position = position;
        item.transform.localScale = scale;
        Renderer renderer = item.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.material = new Material(Shader.Find("Standard"));
            renderer.material.color = colour;
        }
        return item;
    }


    private void BuildTrafficAndStop()
    {
        Color[] colours = { new Color(0.15f, 0.34f, 0.72f), new Color(0.72f, 0.7f, 0.62f), new Color(0.72f, 0.16f, 0.08f) };
        for (int i = 0; i < 5; i++)
        {
            Transform car = CreatePrimitive("Traffic vehicle", PrimitiveType.Cube,
                new Vector3(i % 2 == 0 ? -2.5f : 2.5f, 0.62f, 52 + i * 72),
                new Vector3(1.7f, 1.1f, 3.4f), colours[i % colours.Length]).transform;
            traffic.Add(car);
        }

        for (int stop = 0; stop < stopPositions.Count; stop++)
        {
            float z = stopPositions[stop];
            CreatePrimitive("Bus stop shelter " + (stop + 1), PrimitiveType.Cube, new Vector3(8, 1.6f, z), new Vector3(3.2f, 0.18f, 5), new Color(0.12f, 0.25f, 0.42f));
            CreatePrimitive("Bus stop marker " + (stop + 1), PrimitiveType.Cube, new Vector3(6.2f, 1.2f, z), new Vector3(0.12f, 2.4f, 0.12f), Color.gray);
            if (stop == 0) SpawnPassengersAtStop(z);
        }
    }

    private void SpawnPassengersAtStop(float stopZ)
    {
        waitingPassengers.Clear();
        for (int i = 0; i < 4; i++)
        {
            Transform passenger = CreatePrimitive("Waiting passenger", PrimitiveType.Capsule,
                new Vector3(7.2f + (i % 2) * 0.7f, 0.9f, stopZ - 1.5f + (i / 2) * 1.1f),
                new Vector3(0.42f, 0.9f, 0.42f), i % 2 == 0 ? new Color(0.2f, 0.3f, 0.65f) : new Color(0.65f, 0.28f, 0.16f)).transform;
            waitingPassengers.Add(passenger);
        }
    }

    private void BuildHeadlights()
    {
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject lampObject = new GameObject("Bus headlight");
            lampObject.transform.SetParent(bus, false);
            lampObject.transform.localPosition = new Vector3(side * 0.72f, -0.05f, 4.12f);
            Light lamp = lampObject.AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.range = 32f;
            lamp.spotAngle = 48f;
            lamp.intensity = 0f;
            lamps.Add(lamp);
        }
    }

    private void SetHeadlights(bool enabled)
    {
        headlights = enabled;
        foreach (Light lamp in lamps)
            if (lamp != null) lamp.intensity = headlights ? 2.2f : 0f;
    }

    private void BuildBus()
    {
        bus = new GameObject("Prototype Andhra Passenger Bus").transform;
        bus.position = new Vector3(0, 1.2f, 4);

        GameObject chassis = CreatePrimitive("Bus body", PrimitiveType.Cube, bus.position, new Vector3(2.45f, 2.65f, 8.2f), new Color(0.82f, 0.12f, 0.08f));
        chassis.transform.SetParent(bus, true);
        chassis.transform.localPosition = new Vector3(0, 0.65f, 0);
        chassis.GetComponent<Collider>().enabled = false;

        GameObject lower = CreatePrimitive("Bus lower body", PrimitiveType.Cube, bus.position, new Vector3(2.5f, 0.55f, 8.25f), new Color(0.88f, 0.78f, 0.12f));
        lower.transform.SetParent(bus, true);
        lower.transform.localPosition = new Vector3(0, -0.75f, 0);
        lower.GetComponent<Collider>().enabled = false;

        for (int side = -1; side <= 1; side += 2)
        {
            for (int z = -3; z <= 3; z += 2)
            {
                GameObject window = CreatePrimitive("Passenger window", PrimitiveType.Cube, bus.position, new Vector3(0.035f, 0.9f, 1.45f), new Color(0.12f, 0.28f, 0.38f));
                window.transform.SetParent(bus, true);
                window.transform.localPosition = new Vector3(side * 1.235f, 1.05f, z);
                window.GetComponent<Collider>().enabled = false;
            }
            for (int z = -3; z <= 3; z += 6)
            {
                GameObject wheel = CreatePrimitive("Tyre", PrimitiveType.Cylinder, bus.position, new Vector3(0.85f, 0.28f, 0.85f), Color.black);
                wheel.transform.SetParent(bus, true);
                wheel.transform.localPosition = new Vector3(side * 1.18f, -0.72f, z);
                wheel.transform.localRotation = Quaternion.Euler(0, 0, 90);
                wheel.GetComponent<Collider>().enabled = false;
            }
        }

        BoxCollider collider = bus.gameObject.AddComponent<BoxCollider>();
        collider.center = new Vector3(0, 0.1f, 0);
        collider.size = new Vector3(2.35f, 2.5f, 8.0f);
        busBody = bus.gameObject.AddComponent<Rigidbody>();
        busBody.mass = 8500f;
        busBody.drag = 0.12f;
        busBody.angularDrag = 2.2f;
        busBody.centerOfMass = new Vector3(0, -0.55f, 0);
        busBody.interpolation = RigidbodyInterpolation.Interpolate;
        busBody.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
    }

    private void BuildCamera()
    {
        GameObject cameraObject = new GameObject("Bus chase camera");
        gameCamera = cameraObject.AddComponent<Camera>();
        cameraObject.AddComponent<AudioListener>();
        gameCamera.fieldOfView = 68;
        cameraObject.transform.position = bus.position + new Vector3(0, 5.5f, -10.5f);
        cameraObject.transform.LookAt(bus.position + Vector3.up * 1.2f);
    }

    private void Update()
    {
        throttle = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) || PointerHeld(GetButtonRect("ACCELERATE"))) ? 1f : 0f;
        brake = (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) || PointerHeld(GetButtonRect("BRAKE"))) ? 1f : 0f;
        steer = 0f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) || PointerHeld(GetButtonRect("LEFT"))) steer = -1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) || PointerHeld(GetButtonRect("RIGHT"))) steer = 1f;
        if (Input.GetKeyDown(KeyCode.H)) SetHeadlights(!headlights);
        if (Input.GetKeyDown(KeyCode.E)) boardRequested = true;
        nearBusStop = false;
        if (completedStops < stopPositions.Count)
            nearBusStop = Mathf.Abs(bus.position.z - stopPositions[completedStops]) < 9f && speedKmh < 2f;
        if (nearBusStop && boardRequested)
        {
            int boarded = waitingPassengers.Count;
            passengerCount += boarded;
            moneyEarned += boarded * 25;
            foreach (Transform passenger in waitingPassengers)
                if (passenger != null) Destroy(passenger.gameObject);
            waitingPassengers.Clear();
            completedStops++;
            boardRequested = false;
            if (completedStops < stopPositions.Count)
                SpawnPassengersAtStop(stopPositions[completedStops]);
        }

        speedKmh = busBody.velocity.magnitude * 3.6f;
        Vector3 targetPosition = bus.position + bus.forward * -10.5f + Vector3.up * 5.2f;
        gameCamera.transform.position = Vector3.Lerp(gameCamera.transform.position, targetPosition, Time.deltaTime * 4f);
        gameCamera.transform.LookAt(bus.position + Vector3.up * 1.25f);
    }

    private void FixedUpdate()
    {
        if (busBody == null) return;
        float forwardSpeed = Vector3.Dot(busBody.velocity, bus.forward);
        if (throttle > 0 && forwardSpeed < 27f)
            busBody.AddForce(bus.forward * (throttle * 18000f), ForceMode.Force);
        if (brake > 0)
        {
            Vector3 velocity = busBody.velocity;
            Vector3 forwardVelocity = bus.forward * Vector3.Dot(velocity, bus.forward);
            Vector3 lateralVelocity = velocity - forwardVelocity;
            forwardVelocity = Vector3.MoveTowards(forwardVelocity, Vector3.zero, 12f * brake * Time.fixedDeltaTime);
            busBody.velocity = forwardVelocity + lateralVelocity;
        }
        busBody.AddForce(Vector3.down * 12000f, ForceMode.Force);
        foreach (Transform vehicle in traffic)
        {
            vehicle.position += Vector3.forward * (7f * Time.fixedDeltaTime);
            if (vehicle.position.z > bus.position.z + 145f)
                vehicle.position = new Vector3(vehicle.position.x, vehicle.position.y, bus.position.z - 75f);
        }
        float speedFactor = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / 3f);
        if (Mathf.Abs(steer) > 0.01f && speedFactor > 0.01f)
        {
            float steeringRate = Mathf.Lerp(8f, 26f, speedFactor);
            Quaternion turn = Quaternion.Euler(0, steer * steeringRate * speedFactor * Time.fixedDeltaTime, 0);
            busBody.MoveRotation(busBody.rotation * turn);
        }
        Vector3 localVelocity = bus.transform.InverseTransformDirection(busBody.velocity);
        localVelocity.x = Mathf.Lerp(localVelocity.x, 0, Time.fixedDeltaTime * 1.4f);
        busBody.velocity = bus.transform.TransformDirection(localVelocity);
    }


    private Rect GetButtonRect(string label)
    {
        float w = Mathf.Clamp(Screen.width * 0.17f, 105, 175);
        float h = Mathf.Clamp(Screen.height * 0.12f, 58, 95);
        if (label == "LEFT") return new Rect(18, Screen.height - h - 20, w, h);
        if (label == "RIGHT") return new Rect(28 + w, Screen.height - h - 20, w, h);
        if (label == "ACCELERATE") return new Rect(Screen.width - w - 18, Screen.height - h - 20, w, h);
        return new Rect(Screen.width - w - 18, Screen.height - (h * 2) - 30, w, h);
    }

    private bool PointerHeld(Rect guiRect)
    {
        Vector2 mouse = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
        if (Input.GetMouseButton(0) && guiRect.Contains(mouse)) return true;
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            Vector2 point = new Vector2(touch.position.x, Screen.height - touch.position.y);
            if (touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled && guiRect.Contains(point)) return true;
        }
        return false;
    }

    private void SetHeadlights(bool enabled)
    {
        headlights = enabled;
        foreach (Light lamp in lamps)
            if (lamp != null) lamp.intensity = headlights ? 2.2f : 0f;
    }

    private void OnGUI()
    {
        if (hudStyle == null)
        {
            hudStyle = new GUIStyle(GUI.skin.box) { fontSize = Mathf.Max(16, Screen.width / 45), alignment = TextAnchor.MiddleLeft, normal = { textColor = Color.white } };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = Mathf.Max(15, Screen.width / 50) };
        }

        GUI.Box(new Rect(14, 14, 310, 158), "ANDHRA PRADESH BUS SIMULATOR\nSPEED  " + Mathf.RoundToInt(speedKmh) + " km/h\nPASSENGERS  " + passengerCount + "\nSTOPS  " + completedStops + "/" + stopPositions.Count + "\nFARE EARNED  Rs. " + moneyEarned, hudStyle);

        float w = Mathf.Clamp(Screen.width * 0.17f, 105, 175);
        float h = Mathf.Clamp(Screen.height * 0.12f, 58, 95);
        GUI.Box(GetButtonRect("LEFT"), "LEFT", buttonStyle);
        GUI.Box(GetButtonRect("RIGHT"), "RIGHT", buttonStyle);
        GUI.Box(GetButtonRect("ACCELERATE"), "ACCELERATE", buttonStyle);
        GUI.Box(GetButtonRect("BRAKE"), "BRAKE", buttonStyle);
        if (GUI.Button(new Rect(Screen.width - w - 18, 18, w, 48), headlights ? "LIGHTS ON" : "LIGHTS", buttonStyle))
            SetHeadlights(!headlights);
        if (nearBusStop && GUI.Button(new Rect(Screen.width * 0.5f - 85, Screen.height - h - 22, 170, h), "BOARD PASSENGERS", buttonStyle))
            boardRequested = true;
    }
}
