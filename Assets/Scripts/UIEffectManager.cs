using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class UIEffectManager : MonoBehaviour
{
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
       
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void onPointerEnter() {
        //when the pointer enters the UI element, we can trigger a visual effect, such as changing the color or scale of the UI element
        this.transform.localScale = new Vector3(1.1f, 1.1f, 1.1f);
    }

    public void onPointerExit()
    {
        //when the pointer exits the UI element, we can revert the visual effect, such as changing the color or scale of the UI element back to its original state
        this.transform.localScale = new Vector3(1.0f, 1.0f, 1.0f);
    }

}
