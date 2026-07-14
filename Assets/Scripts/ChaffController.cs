using System.Collections.Generic;
using UnityEngine;

public class ChaffController : MonoBehaviour
{
    [SerializeField] private List<GameObject> misslesLockToYou = new List<GameObject>();
    [SerializeField] private GameObject flareDecoid;
    [SerializeField] private GameObject chaff;

    [SerializeField] private float time;
    [SerializeField] private float timeBtw = 1.2f;
    [SerializeField] private int maxCharges = 18;
    [SerializeField] private int currentCharges;

    public int CurrentCharges => currentCharges;
    public int MaxCharges => maxCharges;
    public int IncomingMissileCount => misslesLockToYou.Count;
    public bool IsReady => currentCharges > 0 && time >= timeBtw;
    public float Cooldown01 => timeBtw <= 0f ? 1f : Mathf.Clamp01(time / timeBtw);

    private void Awake()
    {
        if (currentCharges <= 0)
        {
            currentCharges = maxCharges;
        }
    }

    private void OnEnable()
    {
        if (currentCharges <= 0)
        {
            currentCharges = maxCharges;
        }
    }

    public void Add(GameObject obj)
    {
        if (obj != null && obj.activeSelf && !misslesLockToYou.Contains(obj))
        {
            misslesLockToYou.Add(obj);
        }
    }

    public void Remove(GameObject obj)
    {
        if (obj != null)
        {
            misslesLockToYou.Remove(obj);
        }
    }

    private void Update()
    {
        time += Time.deltaTime;
        RemoveMissingMissles();

        if (Input.GetKeyDown(KeyCode.V))
        {
            if (currentCharges <= 0)
            {
                CombatFeedback.ReportSystem("CHAFF EMPTY", new Color(1f, 0.18f, 0.1f, 1f), 0.8f);
            }
            else if (time < timeBtw)
            {
                CombatFeedback.ReportSystem("CHAFF COOLING", new Color(1f, 0.64f, 0.18f, 1f), 0.6f);
            }
            else
            {
                DeployChaff();
            }
        }
    }

    private void DeployChaff()
    {
        ObjectPooling pool = ObjectPooling.Instance;
        if (pool == null || chaff == null || flareDecoid == null)
        {
            return;
        }

        GameObject obj = pool.GetObject(chaff);
        if (obj == null)
        {
            return;
        }

        obj.transform.position = flareDecoid.transform.position;
        obj.transform.up = flareDecoid.transform.up;
        obj.SetActive(true);

        foreach (GameObject missile in misslesLockToYou)
        {
            if (missile != null && missile.TryGetComponent(out EnemyMissleController missileController))
            {
                missileController.SetTarget(null);
            }
        }

        currentCharges = Mathf.Max(0, currentCharges - 1);
        CombatFeedback.ReportSystem("CHAFF DEPLOYED", new Color(0.18f, 0.78f, 0.82f, 1f), 0.65f);
        time = 0f;
    }

    private void RemoveMissingMissles()
    {
        for (int i = misslesLockToYou.Count - 1; i >= 0; i--)
        {
            if (misslesLockToYou[i] == null || !misslesLockToYou[i].activeSelf)
            {
                misslesLockToYou.RemoveAt(i);
            }
        }
    }
}