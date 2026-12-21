using UnityEngine;
using System.Collections;

public class PlayerInteractor : MonoBehaviour
{
    [Header("Настройки")]
    public float interactRange = 1.5f;
    public Transform holdPoint;
    public LayerMask ignoreLayers;

    [Header("Настройки положения тележки в руках")]
    public Vector3 cartHoldPosition = Vector3.zero;
    public Vector3 cartHoldRotation = new Vector3(0f, 180f, 0f);

    [Header("UI Подсказки")]
    public GameObject boxHintText;
    public GameObject cartHintText;
    public GameObject boxTakeHintText;

    private SupplyBox heldBox;
    private Cart heldCart;
    private SupplyBox boxInSight;
    private Cart cartInSight;
    private Cart handleInSight;

    private Vector3 currentHitPoint;
    private OutlineEffect currentOutline;

    private bool isBoxHintActive = false;
    private bool isCartHintActive = false;
    private bool isBoxTakeHintActive = false;

    void Start()
    {

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        CheckSight();
        UpdateHintTexts();

        if (Input.GetKeyDown(KeyCode.E))
        {
            HandleInteraction();
        }
    }

    void UpdateHintTexts()
    {

        bool showBoxHint = (heldBox != null && cartInSight != null);

        if (showBoxHint && !isBoxHintActive)
        {
            isBoxHintActive = true;
            ShowHint(boxHintText);
        }
        else if (!showBoxHint && isBoxHintActive)
        {
            isBoxHintActive = false;
            HideHint(boxHintText);
        }

        bool showCartHint = (heldBox == null && heldCart == null && handleInSight != null);

        if (showCartHint && !isCartHintActive)
        {
            isCartHintActive = true;
            ShowHint(cartHintText);
        }
        else if (!showCartHint && isCartHintActive)
        {
            isCartHintActive = false;
            HideHint(cartHintText);
        }

        bool showBoxTakeHint = (heldBox == null && heldCart == null && boxInSight != null);

        if (showBoxTakeHint && !isBoxTakeHintActive)
        {
            isBoxTakeHintActive = true;
            ShowHint(boxTakeHintText);
        }
        else if (!showBoxTakeHint && isBoxTakeHintActive)
        {
            isBoxTakeHintActive = false;
            HideHint(boxTakeHintText);
        }
    }

    void ShowHint(GameObject hintObject)
    {
        if (hintObject == null) return;
        hintObject.SetActive(true);

        Animator anim = hintObject.GetComponent<Animator>();
        if (anim != null) anim.Play("Show");
    }

    void HideHint(GameObject hintObject)
    {
        if (hintObject == null) return;

        Animator anim = hintObject.GetComponent<Animator>();
        if (anim != null)
        {
            anim.Play("Hide");
            StartCoroutine(DisableAfterDelay(hintObject, 0.3f));
        }
        else
        {
            hintObject.SetActive(false);
        }
    }

    IEnumerator DisableAfterDelay(GameObject obj, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (obj != null) obj.SetActive(false);
    }

    void HandleInteraction()
    {
        if (heldCart != null)
        {
            DropCart(heldCart);
            heldCart = null;
            return;
        }

        if (heldBox != null)
        {
            if (cartInSight != null)
            {
                if (cartInSight.AddBox(heldBox)) heldBox = null;
            }
            else
            {
                DropBoxOnFloor(heldBox);
                heldBox = null;
            }
            return;
        }

        if (handleInSight != null)
        {
            PickUpCart(handleInSight);
            heldCart = handleInSight;
            return;
        }

        if (boxInSight != null)
        {
            Cart parentCart = boxInSight.GetComponentInParent<Cart>();
            if (parentCart != null) parentCart.RemoveBox();

            PickUpBox(boxInSight);
            heldBox = boxInSight;
            boxInSight = null;

            if (currentOutline != null) currentOutline.SetOutlineActive(false);
            currentOutline = null;
            return;
        }
    }

    void CheckSight()
    {
        Ray ray = Camera.main.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0));
        Debug.DrawRay(ray.origin, ray.direction * 10f, Color.red);

        boxInSight = null;
        cartInSight = null;
        handleInSight = null;

        OutlineEffect newOutline = null;

        if (Physics.Raycast(ray, out RaycastHit hit, 10f, ~ignoreLayers))
        {
            currentHitPoint = hit.point;
            float distanceToPlayer = Vector3.Distance(transform.position, hit.point);

            if (hit.collider.TryGetComponent(out CartHandle handleScript))
            {
                if (distanceToPlayer <= interactRange) handleInSight = handleScript.cart;
            }
            else if (hit.collider.TryGetComponent(out Cart cart))
            {
                if (distanceToPlayer <= interactRange) cartInSight = cart;
            }
            else if (hit.collider.CompareTag("Box"))
            {
                if (hit.collider.TryGetComponent(out SupplyBox box))
                {
                    if (distanceToPlayer <= interactRange)
                    {
                        boxInSight = box;
                        newOutline = hit.collider.GetComponentInParent<OutlineEffect>();
                    }
                }
            }
        }

        if (currentOutline != newOutline)
        {
            if (currentOutline != null) currentOutline.SetOutlineActive(false);
            currentOutline = newOutline;
            if (currentOutline != null) currentOutline.SetOutlineActive(true);
        }
    }

    void PickUpCart(Cart cart)
    {
        cart.transform.SetParent(holdPoint);
        cart.transform.localPosition = cartHoldPosition;
        cart.transform.localRotation = Quaternion.Euler(cartHoldRotation);
        Rigidbody rb = cart.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;
        Collider col = cart.GetComponent<Collider>();
        if (col != null) col.enabled = false;
        Collider handleCol = cart.GetComponentInChildren<CartHandle>().GetComponent<Collider>();
        if (handleCol != null) handleCol.enabled = false;
    }

    void DropCart(Cart cart)
    {
        cart.transform.SetParent(null);
        Rigidbody rb = cart.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = false;
        Collider col = cart.GetComponent<Collider>();
        if (col != null) col.enabled = true;
        Collider handleCol = cart.GetComponentInChildren<CartHandle>().GetComponent<Collider>();
        if (handleCol != null) handleCol.enabled = true;
    }

    void PickUpBox(SupplyBox box)
    {
        box.transform.SetParent(holdPoint);
        box.transform.localPosition = Vector3.zero;
        box.transform.localRotation = Quaternion.identity;
        Rigidbody rb = box.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;
        Collider col = box.GetComponent<Collider>();
        if (col != null) col.enabled = false;
    }

    void DropBoxOnFloor(SupplyBox box)
    {
        box.transform.SetParent(null);
        Rigidbody rb = box.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = false;
        Collider col = box.GetComponent<Collider>();
        if (col != null) col.enabled = true;
    }
}
