using UnityEngine;

public class PlayerShip : MonoBehaviour
{
    public float sideMoveSpeed = 10f;
    public float forwardSpeed = 15f; 

    public float minX = -4.5f; 
    public float maxX = 4.5f;  

    void Update()
    {
        float horizontalInput = Input.GetAxis("Horizontal");

        float horizontalMovement = horizontalInput * sideMoveSpeed * Time.deltaTime;

        float newXPosition = transform.position.x + horizontalMovement;

        newXPosition = Mathf.Clamp(newXPosition, minX, maxX);
       
        transform.position = new Vector3(newXPosition, transform.position.y, transform.position.z);

    }
    
    public float GetForwardSpeed()
    {
        return forwardSpeed;
    }
}
