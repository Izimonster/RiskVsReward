using System;
using System.Collections;
using UnityEngine;

public class MotherScript : MonoBehaviour
{
    private Animator animator;
    private DialogueDriver dialogueDriver;
    public int dialogueCooldown = 500;
    private int currentCD = 0;

    void Start()
    {
        animator = GetComponent<Animator>();
        dialogueDriver = GetComponentInChildren<DialogueDriver>();

        foreach (Collider col in GetComponentsInChildren<Collider>(true))
        {
            if (!col.isTrigger || col.gameObject == gameObject) continue;
            MotherTriggerRelay relay = col.GetComponent<MotherTriggerRelay>();
            if (relay == null)
            {
                relay = col.gameObject.AddComponent<MotherTriggerRelay>();
            }
            relay.mother = this;
        }
    }

    private void Update()
    {
        if (UnityEngine.Random.value < .01f && currentCD > dialogueCooldown)
        {
            dialogueDriver.ShowDialogue("FEED ME");
            currentCD = 0;
        }
        currentCD++;
    }

    private void OnTriggerEnter(Collider other)
    {
        HandleTriggerEnter(other);
    }

    private void OnTriggerExit(Collider other)
    {
        HandleTriggerExit(other);
    }

    public void HandleTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            animator.Play("OpenWide");
        }
    }

    public void HandleTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            animator.Play("Shut");
        }
    }
}

public class MotherTriggerRelay : MonoBehaviour
{
    public MotherScript mother;

    private void OnTriggerEnter(Collider other)
    {
        if (mother != null) mother.HandleTriggerEnter(other);
    }

    private void OnTriggerExit(Collider other)
    {
        if (mother != null) mother.HandleTriggerExit(other);
    }
}
