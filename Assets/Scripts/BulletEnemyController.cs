using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class BulletEnemyController : MonoBehaviour
{
    [SerializeField] private float force;
    [SerializeField] private float muzzleVelocity = 300f;
    [SerializeField] private float inheritedVelocityScale = 1f;
    [SerializeField] private float damage = 8f;
    [SerializeField] private float falloffStart = 560f;
    [SerializeField] private float falloffEnd = 1250f;
    [SerializeField] private float minimumDamageMultiplier = 0.5f;
    [SerializeField] private float lifeTime = 2.6f;

    private Rigidbody rigid;
    private float lifeTimer;
    private bool launched;
    private Vector3 launchPosition;

    public float MuzzleVelocity => muzzleVelocity;

    private void Awake()
    {
        rigid = GetComponent<Rigidbody>();
    }

    private void OnEnable()
    {
        if (rigid == null)
        {
            rigid = GetComponent<Rigidbody>();
        }

        lifeTimer = 0f;
        launched = false;
        launchPosition = transform.position;
        rigid.velocity = Vector3.zero;
        rigid.angularVelocity = Vector3.zero;
    }

    public void Launch(Vector3 direction, Vector3 inheritedVelocity)
    {
        if (rigid == null)
        {
            rigid = GetComponent<Rigidbody>();
        }

        direction = direction.sqrMagnitude <= 0.01f ? transform.forward : direction.normalized;
        transform.forward = direction;
        launchPosition = transform.position;
        rigid.velocity = inheritedVelocity * inheritedVelocityScale + direction * muzzleVelocity;
        rigid.angularVelocity = Vector3.zero;
        launched = true;
    }

    private void Update()
    {
        lifeTimer += Time.deltaTime;
        if (lifeTimer >= lifeTime)
        {
            gameObject.SetActive(false);
        }
    }

    private void FixedUpdate()
    {
        if (rigid != null && !launched && force > 0f)
        {
            rigid.AddForce(transform.forward * force, ForceMode.Force);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag(GameTags.Player) || collision.gameObject.GetComponentInParent<Plane>() != null)
        {
            Damageable damageable = collision.gameObject.GetComponentInParent<Damageable>();
            if (damageable != null)
            {
                damageable.ApplyDamage(GetDamageAtDistance(), gameObject);
            }
        }

        gameObject.SetActive(false);
    }

    private float GetDamageAtDistance()
    {
        float traveled = Vector3.Distance(launchPosition, transform.position);
        float falloff = Mathf.InverseLerp(falloffStart, falloffEnd, traveled);
        return damage * Mathf.Lerp(1f, minimumDamageMultiplier, falloff);
    }
}