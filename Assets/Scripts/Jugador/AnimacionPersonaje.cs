using UnityEngine;

public class AnimacionPersonaje : MonoBehaviour
{
    public Animator animController;

    void Start()
    {
        if (animController == null)
        {
            animController = GetComponentInChildren<Animator>();
        }
    }

    public void AnimationStatesManager(string inputState)
    {
        if (animController == null) return;

        if (inputState == "enterKey")
        {
            animController.SetTrigger("AtaqueCarga");
        }
        else if (inputState == "backspaceKey")
        {
            animController.SetTrigger("AtaqueRapido");
        }
    }
}
