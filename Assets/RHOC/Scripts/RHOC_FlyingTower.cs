//----------------------------------------------
//      Realistic Hovercraft Controller
//
// Copyright © 2015  - 2025 BoneCracker Games
// http://www.bonecrackergames.com
//
//----------------------------------------------

using UnityEngine;
using System.Collections;

public class RHOC_FlyingTower : MonoBehaviour {

    public float rotatespeed = 0.2f;

    private void Update() {

        transform.Rotate(rotatespeed * Time.deltaTime * Vector3.up);

    }

}
