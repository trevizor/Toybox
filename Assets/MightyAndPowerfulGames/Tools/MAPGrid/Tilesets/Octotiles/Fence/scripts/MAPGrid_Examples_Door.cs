using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MAPGrid
{
    public class MAPGrid_Examples_Door : MonoBehaviour
    {
        private bool isOpen = false;

        public Animator doorAnimator;

        public void Update()
        {
            if (Input.GetKeyDown(KeyCode.F))
            {
                ToggleDoor();
            }
        }

        public void ToggleDoor()
        {
            isOpen = !isOpen;

            doorAnimator.SetTrigger(isOpen ? "Open" : "Close");
        }
    }
}