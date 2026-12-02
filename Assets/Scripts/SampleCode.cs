using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Sample MonoBehaviour demonstrating Ratul Structure and Documentation.</summary>
public class SampleCode : MonoBehaviour
{
    // =========================== CONSTANTS ===========================

    private const int MAX_HEALTH = 100;

    // ======================= STATIC FIELDS ==========================
    private static int _totalPlayers;
    public static int TotalPlayers => _totalPlayers;

    // ========================= READONLY FIELDS ======================

    private readonly string _playerId = Guid.NewGuid().ToString();

    // ================= SERIALIZED FIELDS (INSPECTOR) =================

    [Header("Player Settings")]
    [SerializeField] private int _health = MAX_HEALTH;
    [SerializeField] private int _score;

    [Header("Movement Settings")]
    [SerializeField] private float _moveSpeed = 5f;
    [SerializeField] private float _jumpForce = 5f;

    // =================== PRIVATE FIELDS ====================

    private Rigidbody _rigidbody;

    // =========================== PROPERTIES ==========================

    public int Health => _health;
    public int Score => _score;

    // ============================ EVENTS =============================

    public event Action OnPlayerDeath;

    // ======================= UNITY CALLBACKS =========================

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
        _totalPlayers++;
    }

    private void Start()
    {
        InitializePlayer();
    }

    private void Update()
    {
        HandleMovement();
    }

    // ========================= PUBLIC METHODS ========================

    public void TakeDamage(int damage)
    {
        _health -= damage;
        if (_health <= 0) OnPlayerDeath?.Invoke();
    }

    // ========================= STATIC METHODS ========================


    public static void ResetTotalPlayers()
    {
        _totalPlayers = 0;
    }

    // ========================= PRIVATE METHODS =======================

    private void InitializePlayer()
    {
        _score = 0;
        _health = MAX_HEALTH;
    }

    private void HandleMovement()
    {
        float move = Input.GetAxis("Horizontal") * _moveSpeed;
        _rigidbody.velocity = new Vector3(move, _rigidbody.velocity.y, 0);
        if (Input.GetButtonDown("Jump")) Jump();
    }

    private void Jump()
    {
        _rigidbody.AddForce(Vector3.up * _jumpForce, ForceMode.Impulse);
    }

}
