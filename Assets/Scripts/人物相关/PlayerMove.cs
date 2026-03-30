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
    private Vector3 horizontalMove;   // 水平方向
    private float verticalVelocity;   // 垂直速度（y轴）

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
            HandleVerticalMovement(); // 跳跃 & 重力
            HandleHorizontalMovement(); // 前后左右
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

        if (horizontalMove.magnitude > 0.1f)
        {
            transform.forward = horizontalMove;
        }
    }

    void HandleVerticalMovement()
    {
        bool isGrounded = cc.isGrounded;

        // 落地时清除垂直速度
        if (isGrounded && verticalVelocity < 0)
        {
            verticalVelocity = 0f;
        }

        // 跳跃
        if (isGrounded && Input.GetKeyDown(KeyCode.Space))
        {
            verticalVelocity = jumpSpeed;
        }

        // 🔻 只有在空中才应用重力
        if (!isGrounded)
        {
            verticalVelocity -= gravity * Time.deltaTime;
        }
    }

    void ApplyFinalMove()
    {
        // 组合最终移动向量
        Vector3 finalMove = horizontalMove.normalized * speed;
        finalMove += Vector3.up * verticalVelocity;

        cc.Move(finalMove * Time.deltaTime);
    }

    private void LateUpdate()
    {
        // 子物体旋转同步（放在 LateUpdate 更稳）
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
        else
        {
            Debug.LogWarning("Direction after setting y=0 is near zero!");
        }
    }

   
}
