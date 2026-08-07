namespace _Main.PushTree.Development._1_Scripts
{
using UnityEngine;

public class SpriteRotation : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform sprite;

    private void Update()
    {
        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        Plane plane = new Plane(Vector3.up, transform.position);

        if (!plane.Raycast(ray, out float distance))
            return;

        Vector3 mousePosition = ray.GetPoint(distance);
        Vector3 direction = mousePosition - transform.position;

        float angle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;

        sprite.rotation = Quaternion.Euler(90f, angle, 180f);
    }
}
}
