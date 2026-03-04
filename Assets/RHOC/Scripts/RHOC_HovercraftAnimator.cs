//----------------------------------------------
//      Realistic Hovercraft Controller
//
// Copyright © 2015  - 2025 BoneCracker Games
// http://www.bonecrackergames.com
//
//----------------------------------------------

using UnityEngine;
using System.Collections;

public class RHOC_HovercraftAnimator : MonoBehaviour {

    private RHOC_HovercraftController hovercraftController;
    private RHOC_HovercraftController HovercraftController {

        get {

            if (hovercraftController == null)
                hovercraftController = GetComponentInParent<RHOC_HovercraftController>();

            return hovercraftController;

        }

    }

    private Animator driverAnimator;
    private Animator DriverAnimator {

        get {

            if (driverAnimator == null)
                driverAnimator = GetComponent<Animator>();

            return driverAnimator;

        }

    }

    private void Update() {

        if (!HovercraftController || !DriverAnimator)
            return;

        DriverAnimator.SetFloat("steer", HovercraftController.steerInput);

    }

}
