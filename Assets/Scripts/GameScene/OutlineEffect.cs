using UnityEngine;

[RequireComponent(typeof(SupplyBox))]
public class OutlineEffect : MonoBehaviour
{

    public GameObject outlineObject;

    void Start()
    {

        if (outlineObject == null)
        {
            Transform child = transform.Find("OutlineObject");
            if (child != null)
            {
                outlineObject = child.gameObject;
            }
            else
            {
                Debug.LogError($"На префабе {gameObject.name} не найден дочерний объект 'OutlineObject'!");
            }
        }

        SetOutlineActive(false);
    }

    public void SetOutlineActive(bool isActive)
    {
        if (outlineObject != null)
        {
            outlineObject.SetActive(isActive);
        }
    }
}
