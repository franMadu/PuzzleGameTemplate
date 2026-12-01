using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class TitleCover
{
    private static readonly Vector2[] DefaultShadowContact = { new Vector2(.5f, .006f) };

    [SerializeField] private Texture2D landscape;
    [SerializeField] private Texture2D wideLandscape;
    [SerializeField] private Texture2D character;
    [SerializeField] private Vector2 footing;
    [SerializeField] private Vector2 wideFooting;
    [SerializeField, Range(0, 1)] private float portraitSky;
    [SerializeField, Range(.5f, .8f)] private float portraitCenter = .71f;
    [SerializeField] private float characterHeight = .44f;
    [SerializeField] private Vector2 shadowProjection;
    [SerializeField] private Vector2 wideShadowProjection;
    [SerializeField] private Color shadowColor;
    [SerializeField] private Vector2[] shadowContacts;
    [SerializeField] private Texture2D windMask;
    [SerializeField] private Vector2 windStrength;

    public Texture2D Landscape => landscape;
    public Texture2D WideLandscape => wideLandscape;
    public Texture2D Character => character;
    public Vector2 Footing => footing;
    public Vector2 WideFooting => wideFooting;
    public float PortraitSky => portraitSky;
    public float PortraitCenter => portraitCenter;
    public float CharacterHeight => characterHeight;
    public Color ShadowColor => shadowColor;
    public IReadOnlyList<Vector2> ShadowContacts => shadowContacts is { Length: > 0 } ? shadowContacts : DefaultShadowContact;
    public Vector2 ShadowProjection(bool wide) => wide ? wideShadowProjection : shadowProjection;
    public Texture2D WindMask => windMask;
    public Vector2 WindStrength => windStrength;
}
