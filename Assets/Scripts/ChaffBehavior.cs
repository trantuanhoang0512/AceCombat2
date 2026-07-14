using UnityEngine;

public class ChaffBehavior : MonoBehaviour
{
    [SerializeField] private float speed;

    [SerializeField] private float time;
    [SerializeField] private float timeBtw;

    private void OnEnable()
    {
        time = 0f;
    }

    private void Update()
    {
        time += Time.deltaTime;
        if (time >= timeBtw)
        {
            gameObject.SetActive(false);
            return;
        }

        transform.Translate(Vector3.up * speed * Time.deltaTime);
    }
}
