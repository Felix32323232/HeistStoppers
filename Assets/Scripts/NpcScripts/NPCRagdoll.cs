using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// Muñeco de trapo al estilo de Roblox cuando a un NPC le dan un puñetazo: torso y cabeza en una pieza,
// brazos y piernas sueltos. Es solo visual: cada cliente mueve su propio muñeco y la cápsula del NPC,
// que es la que sincroniza la red y usa el juego, sigue haciendo lo mismo que antes.
[RequireComponent(typeof(NPCKnockback))]
public class NPCRagdoll : NetworkBehaviour
{
    [Tooltip("Segundos que tarda en pasar del muñeco a la animación al levantarse.")]
    [SerializeField] float getUpTime = 0.4f;
    [Tooltip("Fuerza con la que el muñeco sigue a la cápsula del NPC en horizontal.")]
    [SerializeField] float follow = 40f;

    const int IgnoreRaycastLayer = 2;
    const float MaxLimpSeconds = 6f;

    Animator animator;
    Transform model;
    Vector3 modelLocalPosition;
    Quaternion modelLocalRotation;
    Collider rootCollider;
    Rigidbody rootBody;
    NPCKnockback knockback;
    SkinnedMeshRenderer[] skins;

    readonly List<Rigidbody> bodies = new List<Rigidbody>();
    readonly List<Collider> colliders = new List<Collider>();
    readonly List<Object> added = new List<Object>();
    readonly List<Transform> blendBones = new List<Transform>();
    Rigidbody hips;

    bool limp;
    bool standPending;
    float limpUntil;
    float standDeadline;
    float standStart = -1f;
    Vector3 lastRootPosition;
    Vector3 rootVelocity;
    Vector3[] savedPositions;
    Quaternion[] savedRotations;

    void Awake()
    {
        knockback = GetComponent<NPCKnockback>();
        rootBody = GetComponent<Rigidbody>();
        rootCollider = GetComponent<Collider>();
        animator = GetComponentInChildren<Animator>(true);
        if (animator == null) return;

        model = animator.transform;
        modelLocalPosition = model.localPosition;
        modelLocalRotation = model.localRotation;
        skins = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);

        // El modelo está en un hijo: el movimiento lo pone el NavMeshAgent, no la animación.
        animator.applyRootMotion = false;
        // Los clips de los Starter Assets llaman a OnFootstep/OnLand, que aquí no existen.
        animator.fireEvents = false;

        // La máscara cuelga del modelo, no de la cabeza: se pasa a la cabeza para que la siga al andar y al caer.
        Transform head = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
        if (head != null)
        {
            var masks = new List<Transform>();
            foreach (Transform child in model)
            {
                if (child.GetComponent<MeshRenderer>() != null) masks.Add(child);
            }
            foreach (Transform mask in masks) mask.SetParent(head, true);
        }
    }

    public override void OnNetworkSpawn()
    {
        lastRootPosition = transform.position;
        if (!IsServer || knockback == null) return;
        knockback.KnockedBack += OnServerKnockedBack;
        knockback.Recovered += OnServerRecovered;
    }

    public override void OnNetworkDespawn()
    {
        if (!IsServer || knockback == null) return;
        knockback.KnockedBack -= OnServerKnockedBack;
        knockback.Recovered -= OnServerRecovered;
    }

    public override void OnDestroy()
    {
        // Si el NPC desaparece tirado en el suelo, el modelo suelto se va con él.
        if (model != null && model.parent != transform) Destroy(model.gameObject);
        base.OnDestroy();
    }

    void OnServerKnockedBack()
    {
        StartCoroutine(SendKnockAfterImpulse());
    }

    IEnumerator SendKnockAfterImpulse()
    {
        // El impulso del golpe se aplica en el siguiente paso de física; así el muñeco sale con la misma velocidad.
        yield return new WaitForFixedUpdate();
        KnockClientRpc(rootBody != null ? rootBody.linearVelocity : Vector3.zero);
    }

    void OnServerRecovered()
    {
        RecoverClientRpc();
    }

    [ClientRpc]
    void KnockClientRpc(Vector3 velocity)
    {
        GoLimp(velocity);
    }

    [ClientRpc]
    void RecoverClientRpc()
    {
        if (!limp) return;
        standPending = true;
        standDeadline = Time.time + 0.6f;
    }

    void Update()
    {
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        rootVelocity = Vector3.Lerp(rootVelocity, (transform.position - lastRootPosition) / dt, 0.5f);
        lastRootPosition = transform.position;

        if (!limp) return;

        // La cápsula tarda unos frames en llegar de pie a este cliente: se espera a verla derecha.
        bool rootUpright = Vector3.Angle(transform.up, Vector3.up) < 5f;
        if ((standPending && (rootUpright || Time.time > standDeadline)) || Time.time > limpUntil)
            StandUp();
    }

    void FixedUpdate()
    {
        if (!limp || hips == null) return;

        // Solo en horizontal: el muñeco cae al suelo por su cuenta pero no se separa de su NPC.
        // Se empuja todo el cuerpo a la vez para que brazos y piernas no lo frenen contra el suelo.
        Vector3 offset = transform.position - hips.position;
        offset.y = 0f;
        float damping = 2f * Mathf.Sqrt(follow);
        foreach (Rigidbody body in bodies)
        {
            Vector3 relative = rootVelocity - body.linearVelocity;
            relative.y = 0f;
            body.AddForce(offset * follow + relative * damping, ForceMode.Acceleration);
        }
    }

    void LateUpdate()
    {
        if (standStart < 0f) return;

        float t = (Time.time - standStart) / getUpTime;
        if (t >= 1f)
        {
            EndBlend();
            return;
        }

        // El Animator ya ha puesto la pose de este frame; se mezcla con la del suelo para levantarse.
        float w = 1f - Mathf.SmoothStep(0f, 1f, t);
        for (int i = 0; i < blendBones.Count; i++)
        {
            Transform bone = blendBones[i];
            if (i == 0) bone.position = Vector3.Lerp(bone.position, savedPositions[i], w);
            bone.rotation = Quaternion.Slerp(bone.rotation, savedRotations[i], w);
        }
    }

    void GoLimp(Vector3 velocity)
    {
        if (animator == null || !animator.isHuman) return;

        if (!limp)
        {
            if (!Build()) return;

            limp = true;
            standStart = -1f;
            animator.enabled = false;
            model.SetParent(null, true);
            foreach (SkinnedMeshRenderer skin in skins) skin.updateWhenOffscreen = true;
        }

        standPending = false;
        limpUntil = Time.time + MaxLimpSeconds;

        foreach (Rigidbody body in bodies)
        {
            body.linearVelocity = velocity;
            body.angularVelocity = Random.insideUnitSphere * 8f;
        }
    }

    void StandUp()
    {
        limp = false;
        standPending = false;

        blendBones.Clear();
        savedPositions = new Vector3[bodies.Count];
        savedRotations = new Quaternion[bodies.Count];
        for (int i = 0; i < bodies.Count; i++)
        {
            blendBones.Add(bodies[i].transform);
            savedPositions[i] = bodies[i].transform.position;
            savedRotations[i] = bodies[i].transform.rotation;
            bodies[i].isKinematic = true;
        }

        model.SetParent(transform, false);
        model.localPosition = modelLocalPosition;
        model.localRotation = modelLocalRotation;
        animator.enabled = true;

        // Si se ha quedado lejos de su cápsula (colgado de una cuerda, por ejemplo) se levanta de golpe, como en Roblox:
        // mezclar desde lejos lo haría deslizarse por el suelo.
        Vector3 gap = savedPositions[0] - transform.position;
        gap.y = 0f;
        if (gap.magnitude > 0.75f) EndBlend();
        else standStart = Time.time;

        // Las piezas físicas se quitan ya; la mezcla solo necesita los huesos.
        ClearParts();
    }

    void EndBlend()
    {
        standStart = -1f;
        foreach (SkinnedMeshRenderer skin in skins) skin.updateWhenOffscreen = false;
    }

    bool Build()
    {
        Transform pelvis = Bone(HumanBodyBones.Hips);
        Transform head = Bone(HumanBodyBones.Head);
        if (pelvis == null || head == null) return false;

        hips = AddBody(pelvis, 3f);
        Vector3 up = head.position - pelvis.position;
        AddCapsule(pelvis, pelvis.position, head.position, 0.17f);
        AddSphere(head, head.position + up.normalized * 0.12f, 0.15f);

        AddLimb(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, 0.6f, 0.065f, 90f);
        AddLimb(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, 0.6f, 0.065f, 90f);
        AddLimb(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, 1f, 0.08f, 60f);
        AddLimb(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, 1f, 0.08f, 60f);

        // Las piezas no chocan entre sí ni con cápsulas de NPC o jugadores: así no empujan nada del juego.
        var others = new List<Collider>();
        if (rootCollider != null) others.Add(rootCollider);
        foreach (NPCKnockback npc in FindObjectsByType<NPCKnockback>(FindObjectsSortMode.None))
        {
            Collider c = npc.GetComponent<Collider>();
            if (c != null && c != rootCollider) others.Add(c);
        }
        foreach (CharacterController player in FindObjectsByType<CharacterController>(FindObjectsSortMode.None))
            others.Add(player);

        for (int i = 0; i < colliders.Count; i++)
        {
            for (int j = i + 1; j < colliders.Count; j++) Physics.IgnoreCollision(colliders[i], colliders[j]);
            foreach (Collider other in others) Physics.IgnoreCollision(colliders[i], other);
        }
        return true;
    }

    void AddLimb(HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones end, float mass, float radius, float swing)
    {
        Transform a = Bone(upper), b = Bone(lower), c = Bone(end);
        if (a == null || b == null || c == null) return;

        Rigidbody body = AddBody(a, mass);
        AddCapsule(a, a.position, b.position, radius);
        AddCapsule(b, b.position, c.position, radius * 0.9f);

        CharacterJoint joint = a.gameObject.AddComponent<CharacterJoint>();
        added.Add(joint);
        joint.connectedBody = hips;
        joint.axis = a.InverseTransformDirection(b.position - a.position).normalized;
        joint.swingAxis = a.InverseTransformDirection(model.right);
        joint.lowTwistLimit = new SoftJointLimit { limit = -20f };
        joint.highTwistLimit = new SoftJointLimit { limit = 20f };
        joint.swing1Limit = new SoftJointLimit { limit = swing };
        joint.swing2Limit = new SoftJointLimit { limit = swing };
        joint.enableProjection = true;
        joint.enablePreprocessing = false;
    }

    Rigidbody AddBody(Transform bone, float mass)
    {
        Rigidbody body = bone.gameObject.AddComponent<Rigidbody>();
        body.mass = mass;
        body.linearDamping = 0.05f;
        body.angularDamping = 0.8f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        bodies.Add(body);
        added.Add(body);
        return body;
    }

    void AddCapsule(Transform bone, Vector3 from, Vector3 to, float radius)
    {
        Vector3 dir = to - from;
        if (dir.sqrMagnitude < 0.0001f) return;

        Transform part = AddPart(bone, (from + to) * 0.5f, Quaternion.LookRotation(dir));
        float scale = Mathf.Max(part.lossyScale.x, 0.0001f);
        CapsuleCollider capsule = part.gameObject.AddComponent<CapsuleCollider>();
        capsule.direction = 2;
        capsule.radius = radius / scale;
        capsule.height = Mathf.Max(dir.magnitude, radius * 2f) / scale;
        colliders.Add(capsule);
    }

    void AddSphere(Transform bone, Vector3 center, float radius)
    {
        Transform part = AddPart(bone, center, Quaternion.identity);
        SphereCollider sphere = part.gameObject.AddComponent<SphereCollider>();
        sphere.radius = radius / Mathf.Max(part.lossyScale.x, 0.0001f);
        colliders.Add(sphere);
    }

    Transform AddPart(Transform bone, Vector3 position, Quaternion rotation)
    {
        var go = new GameObject("RagdollPart") { layer = IgnoreRaycastLayer };
        go.transform.SetParent(bone, false);
        go.transform.SetPositionAndRotation(position, rotation);
        added.Add(go);
        return go.transform;
    }

    void ClearParts()
    {
        // Primero las articulaciones, que dependen de los cuerpos.
        foreach (Object o in added)
        {
            if (o is Joint) Destroy(o);
        }
        foreach (Object o in added)
        {
            if (o != null && !(o is Joint)) Destroy(o);
        }
        added.Clear();
        bodies.Clear();
        colliders.Clear();
        hips = null;
    }

    Transform Bone(HumanBodyBones bone)
    {
        return animator.GetBoneTransform(bone);
    }
}
