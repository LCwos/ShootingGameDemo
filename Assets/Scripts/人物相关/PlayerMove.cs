using UnityEngine;
using Mirror;

public class PlayerMove : NetworkBehaviour
{
    [Header("移动参数")]
    public float speed = 5f;
    public float jumpSpeed = 7f;
    public float gravity = 20f;
    public bool isMoving = true;
    [Header("组件")]
    public CharacterController cc;

    private Vector3 horizontalMove;
    private float verticalVelocity;

    //  供小地图获取玩家移动方向（公开变量）
    public Vector3 MoveDirection { get; private set; }

    void Start()
    {
        if (!isLocalPlayer)
        {
            cc = GetComponent<CharacterController>();
            return;
        }

        cc = GetComponent<CharacterController>();
        if (cc == null)
            Debug.LogError("缺少 CharacterController 组件！");
    }

    void Update()
    {
        if (!isLocalPlayer) return;
        if (isMoving)
        {
            HandleVerticalMovement();
            HandleHorizontalMovement();
            ApplyFinalMove();
        }
        else
        {
            cc.Move(Vector3.zero);
        }
    }

    void HandleHorizontalMovement()
    {
        float v = Input.GetAxis("Vertical");
        float h = Input.GetAxis("Horizontal");

        Transform child0 = transform.GetChild(0);
        horizontalMove = child0.forward * v + child0.right * h;
        horizontalMove.y = 0;

        //  记录当前移动方向（给小地图用）
        MoveDirection = horizontalMove;

        if (horizontalMove.magnitude > 0.1f)
        {
            transform.forward = horizontalMove;
        }
    }

    void HandleVerticalMovement()
    {
        bool isGrounded = cc.isGrounded;

        if (isGrounded && verticalVelocity < 0)
        {
            verticalVelocity = 0f;
        }

        if (isGrounded && Input.GetKeyDown(KeyCode.Space))
        {
            verticalVelocity = jumpSpeed;
        }

        if (!isGrounded)
        {
            verticalVelocity -= gravity * Time.deltaTime;
        }
    }

    void ApplyFinalMove()
    {
        Vector3 finalMove = horizontalMove.normalized * speed;
        finalMove += Vector3.up * verticalVelocity;
        cc.Move(finalMove * Time.deltaTime);
    }

    private void LateUpdate()
    {
        if (!isLocalPlayer) return;

        Transform child0 = transform.GetChild(0);
        Transform child1 = transform.GetChild(1);
        Vector3 direction = child0.forward;
        direction.y = 0;
        if (direction.sqrMagnitude > 0.01f)
        {
            direction.Normalize();
            Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
            child1.rotation = targetRotation;
        }
    }
}