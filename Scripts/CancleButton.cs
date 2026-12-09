using System.Collections;
using PaymentManagement;
using UnityEngine;

public class CancleButton : MonoBehaviour, IHoverInteractable
{
    [SerializeField] ServerResuestManager serverResuestManager;
    public bool IsHovering { get; set; }
    public float progressingTime { get; set; }

    public IEnumerator HoverEffect()
    {
        yield return null;
    }

    public void OnHoverActivated()
    {
        //Debug.Log("Executed!");
        serverResuestManager.RequestCancelPayment();
    }

    public void OnHoverEnter()
    {
        //Debug.Log("Enter!");
    }

    public void OnHoverExit()
    {
        //Debug.Log("Exit!");
    }

    public void OnHoverProgress(float normalizedProgress)
    {
        //Debug.Log("Progress Value : " + normalizedProgress);
    }
}
