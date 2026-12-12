using UnityEngine;
using UnityEngine.InputSystem;


// This script will control the collisions that the mouse player will have with the environment. It will also control the movement of the mouse player. Attach this to the mouse collider prefab.
public class MousePlayer : MonoBehaviour
{
    private Camera mainCam;
    private Rigidbody2D rb;
    private BoxCollider2D boxCollider;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (mainCam == null)
        {
            mainCam = Camera.main;
        }

        rb = GetComponent<Rigidbody2D>();
        boxCollider = GetComponent<BoxCollider2D>();

    }

    // Update is called once per frame
    void Update()
    {
        Vector2 worldPos = Mouse.current.position.ReadValue();
        this.gameObject.transform.position = mainCam.ScreenToWorldPoint(new Vector3(worldPos.x, worldPos.y, 10f));
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("EnemyAttack"))
        {
            // Handle collision with enemy attack
            Debug.Log("Mouse player collided with enemy attack!");
        }
    }

}
