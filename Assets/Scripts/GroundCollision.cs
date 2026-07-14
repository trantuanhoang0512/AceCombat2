using UnityEngine;

public class GroundCollision : MonoBehaviour
{
    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject != null)
        {
            collision.gameObject.SetActive(false);
        }
    }
}
