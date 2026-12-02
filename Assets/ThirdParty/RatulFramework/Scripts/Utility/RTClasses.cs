using System;

using UnityEngine;

[Serializable]
public class GbPadding
{
    [SerializeField] protected float left;
    [SerializeField] protected float right;
    [SerializeField] protected float up;
    [SerializeField] protected float down;

    public float Left { get => left; set => left = value; }
    public float Right { get => right; set => right = value; }
    public float Up { get => up; set => up = value; }
    public float Down { get => down; set => down = value; }

    public GbPadding()
    {
        this.left = 1.5f;
        this.right = 1.5f;
        this.up = 0;
        this.down = 0;
    }
}
