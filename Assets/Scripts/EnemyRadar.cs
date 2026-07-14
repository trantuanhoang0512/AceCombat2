using UnityEngine;

public class EnemyRadar : MonoBehaviour
{
    private Enemy enemy;

    private void Awake()
    {
        enemy = GetComponentInParent<Enemy>();
    }

    private void OnTriggerStay(Collider other)
    {
        if (enemy != null && other.CompareTag(GameTags.Check))
        {
            enemy.islock = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (enemy != null && other.CompareTag(GameTags.Check))
        {
            enemy.islock = false;
        }
    }
}
