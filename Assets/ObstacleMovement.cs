using UnityEngine;


public class ObstacleMovement : MonoBehaviour
{
    private float moveSpeed; 

    public void SetSpeed(float speed)
    {
        moveSpeed = speed;
    }

    
    void Update()
    {
        transform.Translate(Vector3.back * moveSpeed * Time.deltaTime);
       
        if (transform.position.z < -10f) 
        {
            Destroy(gameObject);
        }
    }
}
