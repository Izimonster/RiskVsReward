using UnityEngine;

public class BasketScript : MonoBehaviour
{
    public Vector3 clampLowerBounds;
    public Vector3 clampUpperBounds;

    public Transform basketPos;

    // Update is called once per frame
    void Update()
    {
        transform.localRotation = Quaternion.Euler(
            new Vector3(
            Mathf.Clamp(transform.localRotation.x, clampLowerBounds.x, clampUpperBounds.x),
            Mathf.Clamp(transform.localRotation.y, clampLowerBounds.y, clampUpperBounds.y),
            Mathf.Clamp(transform.localRotation.z, clampLowerBounds.z, clampUpperBounds.z)));
    }

    public void AddToBasket(GameObject toAdd)
    {
        Instantiate(toAdd, basketPos.position, Quaternion.identity);
    }
}
