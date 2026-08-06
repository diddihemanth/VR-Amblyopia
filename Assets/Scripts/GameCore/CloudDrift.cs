using UnityEngine;

public class CloudDrift : MonoBehaviour
{
    float speed;

    void Start()
    {
        speed = Random.Range(0.2f, 0.6f);
    }

    void Update()
    {
        transform.position += Vector3.right * speed * Time.deltaTime;
        if (transform.position.x > 12f)
            transform.position = new Vector3(
                -12f, transform.position.y,
                transform.position.z);
    }
}