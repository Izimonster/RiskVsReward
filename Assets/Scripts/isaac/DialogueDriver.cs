using System;
using System.Collections;
using Febucci.TextAnimatorForUnity;
using TMPro;
using UnityEngine;

public class DialogueDriver : MonoBehaviour
{
    
    public TypewriterComponent typewriter;
    private void Awake()
    {
        
    }

    public void ShowDialogue(string dialogue, float duration = 2f)
    {
        typewriter.ShowText(dialogue);
        StartCoroutine(HideDialogue(duration));
    }

    private IEnumerator HideDialogue(float duration)
    {
        yield return new WaitForSeconds(duration);
        typewriter.StartDisappearingText();
    }
}
