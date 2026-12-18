using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SpiderLogic : MonoBehaviour
{
    const float toDegrees = (Mathf.PI / 180f);
    const float swingingDecelerationAngleDistance = 621.5f;

    float swingingEndEasingDecelerationDividend = (((90f * Mathf.Exp(1f)) / (Mathf.Exp(1f) - 1f)) / Mathf.Exp(1f));
    float swingingEndEasingDecelerationDivisor = ((90f * Mathf.Exp(1f)) / (Mathf.Exp(1f) - 1f));

    public GameplayMenuManager menuManager;

    public GameObject webGrappleLine;

    GameObject friendlySpider;
    SkinnedMeshRenderer spookySpider;

    NewSpiderController spiderAnimationPlayer;

    public bool arachnophobiaMode;

    public bool dead;
    public bool won;

    public float currentSpawnX;
    public float currentSpawnY;
    public float currentSpawnZ;

    public float facingAngle;
    public float strafeAngle;

    Camera camera;

    Vector3 walkingDirection;

    float gravity;
    float downwardVelocity;
    int playState;
    public int BathWebMotion => webGrappleRetracting ? 0 : playState == 9 ? 2 : (playState == 6 || playState == 7) ? 1 : 0;
    public GameObject BathAnchor => playState == 7 ? grappleSecondarySurface : grappleSurface;
    public bool BathGrounded => playState == 0;
    public Vector3? GrappleTakeoff { get; set; }

    bool againstWall;
    GameObject currentWall;

    bool leftMouseActive;
    bool rightMouseActive;
    bool webGrappleActive;
    bool webGrappleRetracting;
    bool webGrappleCanJump;
    bool webReelingLimitReached;
    bool forbidReeledInWebGrappling;

    int webGrappleRetractTimer;

    Vector3 grapplePivot;
    Vector3 grappleStart;
    Vector3 grappleWebLinePivot1;
    Vector3 grappleWebLinePivot2;
    Vector3 grappleWebLineStart;
    GameObject grappleSurface;
    GameObject grappleSecondarySurface;

    GameObject grappleLine1;
    GameObject grappleLine2;

    float grappleDistance;
    float grapplePivotLateralAngle;
    float grapplePivotVerticalAngle;

    Ray groundCheck;
    Ray wallCheck;
    Ray ceilingCheck;

    RaycastHit hit;

    float movingSpeed;
    float strafingSpeed;
    float flankingSpeed;
    float reelingSpeed;
    float swingingBaseSpeed;
    float swingingArcSpeed;
    float swingingLeanSpeed;

    int swingingState;
    int swingingReelBufferTimer;

    int menuWaitTimer;

    float forwardSpeed;
    float horizontalSpeed;
    float wallSlideForwardSpeed;
    float wallSlideHorizontalSpeed;

    GameObject prevSurface;

    bool[] surroundingWallCollisionStrikes = new bool[8];
    RaycastHit[] surroundingWallCollisionHitWallObjects = new RaycastHit[8];

    // Start is called before the first frame update
    void Start()
    {
        Application.targetFrameRate = 60;
        friendlySpider = transform.Find("TheGreatIndoorsSpider").gameObject;
        spookySpider = transform.Find("SpiderPlayer/New Spider/Cube").gameObject.GetComponent<SkinnedMeshRenderer>();
        spiderAnimationPlayer = transform.Find("SpiderPlayer").GetComponent<NewSpiderController>();
        camera = Camera.main;
        gravity = 0.001f;
        downwardVelocity = 0f;
        playState = 2;
        againstWall = false;
        currentWall = null;
        leftMouseActive = false;
        rightMouseActive = false;
        webGrappleActive = false;
        webGrappleRetracting = false;
        webGrappleCanJump = true;
        webReelingLimitReached = false;
        forbidReeledInWebGrappling = false;
        webGrappleRetractTimer = 50;
        grapplePivot = new Vector3(0, 0, 0);
        grappleStart = new Vector3(0, 0, 0);
        grappleWebLinePivot1 = new Vector3(0, 0, 0);
        grappleWebLinePivot2 = new Vector3(0, 0, 0);
        grappleWebLineStart = new Vector3(0, 0, 0);
        grappleSurface = null;
        grappleSecondarySurface = null;
        grappleLine1 = null;
        grappleLine2 = null;
        grappleDistance = 0f;
        grapplePivotLateralAngle = 0f;
        grapplePivotVerticalAngle = 0f;
        movingSpeed = 0f;
        strafingSpeed = 0f;
        flankingSpeed = 0f;
        reelingSpeed = 0f;
        swingingBaseSpeed = 0f;
        swingingArcSpeed = 0f;
        swingingLeanSpeed = 0f;
        swingingState = 0;
        swingingReelBufferTimer = 100;
        menuWaitTimer = 300;
        forwardSpeed = 0f;
        horizontalSpeed = 0f;
        wallSlideForwardSpeed = 0f;
        wallSlideHorizontalSpeed = 0f;
        dead = false;
        won = false;
        facingAngle = 0f;
        strafeAngle = 0f;
        walkingDirection = new Vector3(0, 0, 0);
        prevSurface = null;
        this.transform.position = new Vector3(currentSpawnX, currentSpawnY, currentSpawnZ);
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        friendlySpider.SetActive(arachnophobiaMode);
        spookySpider.enabled = !arachnophobiaMode;

        float speedOffset;
        float strafingOffset;
        float reelingOffset;
        float leaningOffset;

        speedOffset = 0f;
        strafingOffset = 0f;
        reelingOffset = 0f;
        leaningOffset = 0f;

        forwardSpeed = 0f;
        horizontalSpeed = 0f;


        // Check for player movement inputs
        if (Input.GetKey(KeyCode.W))
        {
            speedOffset += 0.0025f;
            leaningOffset += 1f;
        }
        if (Input.GetKey(KeyCode.S))
        {
            speedOffset -= 0.0025f;
            leaningOffset -= 1f;
        }

        if (Input.GetKey(KeyCode.A))
        {
            strafingOffset -= 0.0025f;
        }
        if (Input.GetKey(KeyCode.D))
        {
            strafingOffset += 0.0025f;
        }

        if (Input.GetKey(KeyCode.Space))
        {
            reelingOffset += 0.0025f;
        }


        // Move the player in the side direction they're strafing
        if (strafingOffset == 0 && strafingSpeed != 0)
        {
            strafingSpeed -= 0.0025f * Mathf.Sign(strafingSpeed);
        }
        else
        {
            strafingSpeed += strafingOffset;
        }

        if (Mathf.Abs(strafingSpeed) < 0.0001f)
        {
            strafingSpeed = 0f;
        }


        // Cap the player's strafing speed
        if (strafingSpeed > 0.0425f)
        {
            strafingSpeed = 0.0425f;
        }
        if (strafingSpeed < -0.0425f)
        {
            strafingSpeed = -0.0425f;
        }

        // Turn the player to the direction they're facing
        facingAngle = (facingAngle + 360) % 360;

        // Move the player in the front direction they're facing
        if (speedOffset == 0 && movingSpeed != 0)
        {
            movingSpeed -= 0.0025f * Mathf.Sign(movingSpeed);
        }
        else if (Mathf.Abs(movingSpeed) <= 0.0425f)
        {
            movingSpeed += speedOffset;
        }

        // Limit the player's moving speed to stabilize to a normal moving speed or no moving speed
        if (movingSpeed > 0.0425f)
        {
            if (Mathf.Abs(movingSpeed) - 0.0425 < 0.0025)
            {
                movingSpeed = 0.0425f;
            }
            else
            {
                movingSpeed -= 0.0025f;
            }
        }
        if (movingSpeed < -0.0425f)
        {
            if (Mathf.Abs(movingSpeed) - 0.0425 < 0.0025)
            {
                movingSpeed = -0.0425f;
            }
            else
            {
                movingSpeed += 0.0025f;
            }
        }

        if (Mathf.Abs(movingSpeed) < 0.001f)
        {
            movingSpeed = 0f;
        }

        // Face the player in the facing angle direction
        if (!dead && !won)
        {
            this.transform.rotation = Quaternion.Euler(this.transform.rotation.eulerAngles.x, facingAngle, this.transform.rotation.eulerAngles.z);
        }

        // Find the angle of the player's front moving speed and side strafing speed
        strafeAngle = (Mathf.Atan2(movingSpeed, strafingSpeed) * Mathf.Rad2Deg);

        // Find the overall speed of the player's combined movements
        // This is a vector magnitude representing the speed of where the player is laterally trying to move to
        flankingSpeed = Mathf.Max(Mathf.Abs(movingSpeed), Mathf.Abs(strafingSpeed));

        float axisForwardSpeed;
        float axisHorizontalSpeed;

        // Find how fast the player is moving forward and horizontally (both axis-alligned) based on the influence of their facing angle and strafing angle
        // These values are both axis-alligned to the default world rotation (0, 0, 0)
        // (True North/True South (Z-Axis) & True East/True West (X-Axis))
        axisForwardSpeed = Mathf.Abs(Mathf.Sin(strafeAngle * toDegrees)) * movingSpeed;
        axisHorizontalSpeed = Mathf.Abs(Mathf.Cos(strafeAngle * toDegrees)) * strafingSpeed;

        // Find how fast the player is moving forward and horizontally (both alligned to the player's facing angle)
        forwardSpeed = (Mathf.Cos(facingAngle * toDegrees) * axisForwardSpeed) + (Mathf.Sin(facingAngle * toDegrees) * -axisHorizontalSpeed);
        horizontalSpeed = (Mathf.Sin(facingAngle * toDegrees) * axisForwardSpeed) + (Mathf.Cos(facingAngle * toDegrees) * axisHorizontalSpeed);

        forwardSpeed *= (100f * Time.deltaTime);
        horizontalSpeed *= (100f * Time.deltaTime);

        // Find the direction of the player's flanking speed vector
        // This will point in the direction of where the player is laterally trying to move to
        walkingDirection = new Vector3(0f, facingAngle + (90 - strafeAngle), 0f);

        // Fix the walking direction vector to point to the player's facing angle if they're not moving
        if (movingSpeed == 0 && strafingSpeed == 0)
        {
            walkingDirection = new Vector3(0f, facingAngle, 0f);
        }

        // Initialize the collision ray checks
        groundCheck = new Ray();
        wallCheck = new Ray();
        ceilingCheck = new Ray();

        // Initialize the position the player is trying to move into
        Vector3 nextIntendedPosition = new Vector3(0, 0, 0);

        // Check if the player has shot a web grapple line and if that line's grapple hit point is in a valid spot for the player to pivot from or move into 
        if (Input.GetMouseButton(0) && !leftMouseActive && !webGrappleActive && !forbidReeledInWebGrappling && !dead && !won)
        {
            leftMouseActive = true;

            if (Physics.Raycast(camera.transform.position, camera.transform.forward, out hit, 1000f))
            {
                grapplePivot = new Vector3(this.transform.position.x - hit.point.x, this.transform.position.z - hit.point.z, 0);
                float angleCheck = (Mathf.Atan2(grapplePivot.x, grapplePivot.y) * Mathf.Rad2Deg) - facingAngle;

                if (Mathf.Cos(angleCheck * toDegrees) <= 0)
                {
                    grappleSurface = hit.collider.gameObject;
                    grapplePivot = new Vector3(hit.point.x - (((-0.5f) * -Mathf.Sin(grappleSurface.transform.rotation.eulerAngles.y * toDegrees)) * Mathf.Abs(Mathf.Cos(grappleSurface.transform.rotation.eulerAngles.x * toDegrees))), hit.point.y - ((-0.4f) * Mathf.Sin(grappleSurface.transform.rotation.eulerAngles.x * toDegrees)), hit.point.z - (((-0.5f) * -Mathf.Cos(grappleSurface.transform.rotation.eulerAngles.y * toDegrees)) * Mathf.Abs(Mathf.Cos(grappleSurface.transform.rotation.eulerAngles.x * toDegrees))));
                    grappleStart = new Vector3(this.transform.position.x, this.transform.position.y - 0.12f, this.transform.position.z);
                    float distanceCheck = Vector3.Distance(grappleStart, grapplePivot);
                    SurfaceLogic targetFace = grappleSurface.GetComponent<SurfaceLogic>();
                    if (GrappleTakeoff.HasValue)
                        distanceCheck = Mathf.Max(distanceCheck, Vector3.Distance(GrappleTakeoff.Value, grapplePivot));
                    if (targetFace && (!targetFace.limitPlayerGrappleDistance ||
                        (targetFace.maxAllowedGrappleDistance > 0f && distanceCheck <= targetFace.maxAllowedGrappleDistance)))
                    {
                        spiderAnimationPlayer.cueAnimAttacking = true;
                        grappleSurface.GetComponent<SurfaceLogic>().eventPlayerWebGrappleLineConnected();
                        webGrappleActive = true;
                        againstWall = false;
                        grappleWebLineStart = new Vector3(this.transform.position.x + (Mathf.Sin((facingAngle + 180) * toDegrees) * 0.43f), this.transform.position.y - 0.12f, this.transform.position.z + (Mathf.Cos((facingAngle + 180) * toDegrees) * 0.43f));
                        grappleWebLinePivot1 = new Vector3(hit.point.x, hit.point.y, hit.point.z);
                        grappleLine1 = Instantiate(webGrappleLine, grappleWebLineStart, this.transform.rotation);
                        camera.GetComponent<MouseAimCamera>().locked = true;
                        switch (playState)
                        {
                            case 0: // grounded (The player is walking on the ground)
                                playState = 3; // standstill grapple (The player has latched their web grapple onto a surface while standing still)
                                break;
                            case 1: // ascending (The player is rising in the air from a jump)
                                playState = 4; // ascending grapple (The player has latched their web grapple onto a surface while rising in the air)
                                break;
                            case 2: // descending (The player is falling down through the air)
                                playState = 5; // descending grapple (The player has latched their web grapple onto a surface while falling down through the air)
                                break;
                            case 7: // reeled in (The player has completely closed the distance between themself and the current grapple hit point and is stationary at the grapple hit point)
                                playState = 8; // reeled in grapple (The player has latched their web grapple onto a surface while stationary at the initial grapple hit point)
                                break;
                        }
                    }
                }
            }
        }

        // Check if the player is not holding the left mouse button
        if (leftMouseActive && !Input.GetMouseButton(0))
        {
            leftMouseActive = false;
        }

        // Check if the player is not holding the right mouse button
        if (rightMouseActive && !Input.GetMouseButton(1))
        {
            rightMouseActive = false;
        }

        // Animate the player's web grapple line reeling back to the player's position after it's broken
        if (webGrappleRetracting)
        {
            webGrappleRetractTimer--;

            if (webGrappleRetractTimer <= 0)
            {
                webGrappleRetractTimer = 50;
                webGrappleRetracting = false;
                webGrappleActive = false;
                Destroy(grappleLine1);
            }
        }

        bool swingForbidden = false;
        bool grappleActionInterrupted = false;

        if (dead && !won)
        {
            if ((playState == 7) || (playState == 8))
            {
                Destroy(grappleLine2);
            }
            if (webGrappleActive)
            {
                webGrappleRetractTimer = 50;
                webGrappleRetracting = false;
                webGrappleActive = false;
                Destroy(grappleLine1);
            }
            playState = 10;
        }

        if (won)
        {
            if ((playState == 7) || (playState == 8))
            {
                Destroy(grappleLine2);
            }
            if (webGrappleActive)
            {
                webGrappleRetractTimer = 50;
                webGrappleRetracting = false;
                webGrappleActive = false;
                Destroy(grappleLine1);
            }
            playState = 11;
        }

        // Model the player's behavior to allow them to perform actions in the game world
        switch (playState) // This is a state machine representing what action the player is currently performing
        {
            case 0: // grounded (The player is walking on the ground)

                if (flankingSpeed > 0f)
                {
                    spiderAnimationPlayer.cueAnimWalking = true;
                }
                else
                {
                    spiderAnimationPlayer.cueAnimEndWalking = true;
                }

                webReelingLimitReached = false;
                webGrappleCanJump = true;

                // Check for any close by walls
                processStandardWallCollisions();


                groundCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y, this.transform.position.z), -transform.up);
                bool leftFloor = false;
                bool stepBack = false;
                nextIntendedPosition = new Vector3(this.transform.position.x, this.transform.position.y, this.transform.position.z);

                if (Physics.Raycast(groundCheck, out hit, 0.6f))
                // If the player is on solid ground move them based on the ground's slope
                {
                    if (hit.collider.TryGetComponent(out Transform t))
                    {
                        if (t.GetComponent<SurfaceLogic>().surfaceType != 2)
                        {
                            nextIntendedPosition = new Vector3(nextIntendedPosition.x, nextIntendedPosition.y + (0.5f - (nextIntendedPosition.y - hit.point.y)) + (forwardSpeed * (Mathf.Cos(t.rotation.eulerAngles.y * toDegrees) * Mathf.Cos(t.rotation.eulerAngles.x * toDegrees))), nextIntendedPosition.z + (forwardSpeed * (Mathf.Sin(t.rotation.eulerAngles.x * toDegrees) + (Mathf.Abs(Mathf.Sin(t.rotation.eulerAngles.y * toDegrees)) * (1 - Mathf.Sin(t.rotation.eulerAngles.x * toDegrees))))));
                            nextIntendedPosition = new Vector3(nextIntendedPosition.x + (horizontalSpeed * (Mathf.Sin(t.rotation.eulerAngles.x * toDegrees) + (Mathf.Abs(Mathf.Cos(t.rotation.eulerAngles.y * toDegrees)) * (1 - Mathf.Sin(t.rotation.eulerAngles.x * toDegrees))))), nextIntendedPosition.y + (0.5f - (nextIntendedPosition.y - hit.point.y)) + (horizontalSpeed * (Mathf.Sin(t.rotation.eulerAngles.y * toDegrees) * Mathf.Cos(t.rotation.eulerAngles.x * toDegrees))), nextIntendedPosition.z);
                            prevSurface = hit.collider.gameObject;
                        }
                        else
                        {
                            // Try to move the player out of a ceiling
                            nextIntendedPosition = new Vector3(nextIntendedPosition.x, nextIntendedPosition.y - (forwardSpeed * (Mathf.Cos(prevSurface.transform.rotation.eulerAngles.y * toDegrees) * Mathf.Cos(prevSurface.transform.rotation.eulerAngles.x * toDegrees))), nextIntendedPosition.z - (forwardSpeed * (Mathf.Sin(prevSurface.transform.rotation.eulerAngles.x * toDegrees) + (Mathf.Abs(Mathf.Sin(prevSurface.transform.rotation.eulerAngles.y * toDegrees)) * (1 - Mathf.Sin(prevSurface.transform.rotation.eulerAngles.x * toDegrees))))));
                            nextIntendedPosition = new Vector3(nextIntendedPosition.x - (horizontalSpeed * (Mathf.Sin(prevSurface.transform.rotation.eulerAngles.x * toDegrees) + (Mathf.Abs(Mathf.Cos(prevSurface.transform.rotation.eulerAngles.y * toDegrees)) * (1 - Mathf.Sin(prevSurface.transform.rotation.eulerAngles.x * toDegrees))))), nextIntendedPosition.y - (horizontalSpeed * (Mathf.Sin(prevSurface.transform.rotation.eulerAngles.y * toDegrees) * Mathf.Cos(prevSurface.transform.rotation.eulerAngles.x * toDegrees))), nextIntendedPosition.z);
                            stepBack = true;
                        }
                    }
                }
                else
                {
                    if (Physics.Raycast(groundCheck, out hit, 0.8f))
                    // If the player is in the air but has some ground close by under them snap them down to that nearest ground level
                    // This should feel more natural than falling a bit to the lower ground level
                    {
                        if (hit.collider.TryGetComponent(out Transform t))
                        {
                            if (t.GetComponent<SurfaceLogic>().surfaceType != 2)
                            {
                                nextIntendedPosition = new Vector3(nextIntendedPosition.x, nextIntendedPosition.y + (0.5f - (nextIntendedPosition.y - hit.point.y)) + (forwardSpeed * (Mathf.Cos(t.rotation.eulerAngles.y * toDegrees) * Mathf.Cos(t.rotation.eulerAngles.x * toDegrees))), nextIntendedPosition.z + (forwardSpeed * (Mathf.Sin(t.rotation.eulerAngles.x * toDegrees) + (Mathf.Abs(Mathf.Sin(t.rotation.eulerAngles.y * toDegrees)) * (1 - Mathf.Sin(t.rotation.eulerAngles.x * toDegrees))))));
                                nextIntendedPosition = new Vector3(nextIntendedPosition.x + (horizontalSpeed * (Mathf.Sin(t.rotation.eulerAngles.x * toDegrees) + (Mathf.Abs(Mathf.Cos(t.rotation.eulerAngles.y * toDegrees)) * (1 - Mathf.Sin(t.rotation.eulerAngles.x * toDegrees))))), nextIntendedPosition.y + (0.5f - (nextIntendedPosition.y - hit.point.y)) + (horizontalSpeed * (Mathf.Sin(t.rotation.eulerAngles.y * toDegrees) * Mathf.Cos(t.rotation.eulerAngles.x * toDegrees))), nextIntendedPosition.z);
                                prevSurface = hit.collider.gameObject;
                            }
                            else
                            {
                                // Try to move the player out of a ceiling
                                nextIntendedPosition = new Vector3(nextIntendedPosition.x, nextIntendedPosition.y - (forwardSpeed * (Mathf.Cos(prevSurface.transform.rotation.eulerAngles.y * toDegrees) * Mathf.Cos(prevSurface.transform.rotation.eulerAngles.x * toDegrees))), nextIntendedPosition.z - (forwardSpeed * (Mathf.Sin(prevSurface.transform.rotation.eulerAngles.x * toDegrees) + (Mathf.Abs(Mathf.Sin(prevSurface.transform.rotation.eulerAngles.y * toDegrees)) * (1 - Mathf.Sin(prevSurface.transform.rotation.eulerAngles.x * toDegrees))))));
                                nextIntendedPosition = new Vector3(nextIntendedPosition.x - (horizontalSpeed * (Mathf.Sin(prevSurface.transform.rotation.eulerAngles.x * toDegrees) + (Mathf.Abs(Mathf.Cos(prevSurface.transform.rotation.eulerAngles.y * toDegrees)) * (1 - Mathf.Sin(prevSurface.transform.rotation.eulerAngles.x * toDegrees))))), nextIntendedPosition.y - (horizontalSpeed * (Mathf.Sin(prevSurface.transform.rotation.eulerAngles.y * toDegrees) * Mathf.Cos(prevSurface.transform.rotation.eulerAngles.x * toDegrees))), nextIntendedPosition.z);
                                stepBack = true;
                            }
                        }
                    }
                    else
                    // If the player is in the air but close to the last ground they left give them some extra air ground space before they begin falling
                    {
                        Vector3 floorFloatPoint = this.transform.position;

                        floorFloatPoint = new Vector3(this.transform.position.x - prevSurface.transform.position.x, this.transform.position.y, this.transform.position.z - prevSurface.transform.position.z);

                        float newAngle = (Mathf.Atan2(floorFloatPoint.z, floorFloatPoint.x) * Mathf.Rad2Deg) + prevSurface.transform.rotation.eulerAngles.y;

                        floorFloatPoint = new Vector3(Mathf.Cos(newAngle * toDegrees) * Mathf.Sin(prevSurface.transform.rotation.eulerAngles.x * toDegrees), floorFloatPoint.y, Mathf.Sin(newAngle * toDegrees));

                        newAngle = (Mathf.Atan2(floorFloatPoint.z, floorFloatPoint.x) * Mathf.Rad2Deg) - prevSurface.transform.rotation.eulerAngles.z;

                        Vector3 groundedPoint = new Vector3(this.transform.position.x, this.transform.position.y - 0.5f, this.transform.position.z);

                        float magnitude = Vector3.Distance(groundedPoint, prevSurface.transform.position);

                        Vector2 surfaceEdge = new Vector2((prevSurface.transform.lossyScale.x * 0.5f), (prevSurface.transform.lossyScale.y * 0.5f));

                        floorFloatPoint = new Vector3(Mathf.Abs(Mathf.Cos(newAngle * toDegrees) * magnitude), this.transform.position.y, Mathf.Abs(Mathf.Sin(newAngle * toDegrees) * magnitude));

                        if ((floorFloatPoint.x - surfaceEdge.x) < 0.45f && (floorFloatPoint.z - surfaceEdge.y) < 0.45f)
                        {
                            nextIntendedPosition = new Vector3(nextIntendedPosition.x, nextIntendedPosition.y + (forwardSpeed * (Mathf.Cos(prevSurface.transform.rotation.eulerAngles.y * toDegrees) * Mathf.Cos(prevSurface.transform.rotation.eulerAngles.x * toDegrees))), nextIntendedPosition.z + (forwardSpeed * (Mathf.Sin(prevSurface.transform.rotation.eulerAngles.x * toDegrees) + (Mathf.Abs(Mathf.Sin(prevSurface.transform.rotation.eulerAngles.y * toDegrees)) * (1 - Mathf.Sin(prevSurface.transform.rotation.eulerAngles.x * toDegrees))))));
                            nextIntendedPosition = new Vector3(nextIntendedPosition.x + (horizontalSpeed * (Mathf.Sin(prevSurface.transform.rotation.eulerAngles.x * toDegrees) + (Mathf.Abs(Mathf.Cos(prevSurface.transform.rotation.eulerAngles.y * toDegrees)) * (1 - Mathf.Sin(prevSurface.transform.rotation.eulerAngles.x * toDegrees))))), nextIntendedPosition.y + (horizontalSpeed * (Mathf.Sin(prevSurface.transform.rotation.eulerAngles.y * toDegrees) * Mathf.Cos(prevSurface.transform.rotation.eulerAngles.x * toDegrees))), nextIntendedPosition.z);
                        }
                        else
                        {
                            // The player has left the ground they were standing on
                            nextIntendedPosition = new Vector3(nextIntendedPosition.x, nextIntendedPosition.y + (forwardSpeed * (Mathf.Cos(prevSurface.transform.rotation.eulerAngles.y * toDegrees) * Mathf.Cos(prevSurface.transform.rotation.eulerAngles.x * toDegrees))), nextIntendedPosition.z + (forwardSpeed * (Mathf.Sin(prevSurface.transform.rotation.eulerAngles.x * toDegrees) + (Mathf.Abs(Mathf.Sin(prevSurface.transform.rotation.eulerAngles.y * toDegrees)) * (1 - Mathf.Sin(prevSurface.transform.rotation.eulerAngles.x * toDegrees))))));
                            nextIntendedPosition = new Vector3(nextIntendedPosition.x + (horizontalSpeed * (Mathf.Sin(prevSurface.transform.rotation.eulerAngles.x * toDegrees) + (Mathf.Abs(Mathf.Cos(prevSurface.transform.rotation.eulerAngles.y * toDegrees)) * (1 - Mathf.Sin(prevSurface.transform.rotation.eulerAngles.x * toDegrees))))), nextIntendedPosition.y + (horizontalSpeed * (Mathf.Sin(prevSurface.transform.rotation.eulerAngles.y * toDegrees) * Mathf.Cos(prevSurface.transform.rotation.eulerAngles.x * toDegrees))), nextIntendedPosition.z);
                            leftFloor = true;
                        }

                    }

                }

                ceilingCheck = new Ray(new Vector3(nextIntendedPosition.x, nextIntendedPosition.y - 0.48f, nextIntendedPosition.z), transform.up);

                // Try to prevent the player from entering ceilings
                if (Physics.Raycast(ceilingCheck, out hit, 0.5f))
                {
                    if (hit.collider.TryGetComponent(out Transform t))
                    {
                        if (t.GetComponent<SurfaceLogic>().surfaceType != 2)
                        {
                            this.transform.position = nextIntendedPosition;
                            if (leftFloor)
                            {
                                playState = 2;
                            }
                        }
                        else if (stepBack)
                        {
                            this.transform.position = nextIntendedPosition;
                        }
                    }
                }
                else
                {
                    this.transform.position = nextIntendedPosition;
                    if (leftFloor)
                    {
                        playState = 2;
                    }
                    else if (stepBack)
                    {
                        this.transform.position = nextIntendedPosition;
                    }
                }

                // Make the player jump while grounded
                if (Input.GetKey(KeyCode.Space))
                {
                    downwardVelocity = 0.055f;
                    movingSpeed += (movingSpeed * 2);
                    playState = 1;
                    spiderAnimationPlayer.cueAnimEndWalking = true;
                    spiderAnimationPlayer.cueAnimJumping = true;
                }
                break;
            case 1: // ascending (The player is rising in the air from a jump)

                spiderAnimationPlayer.cueAnimEndWalking = true;

                webReelingLimitReached = false;

                // Accellerate the player downward at a constant rate
                downwardVelocity -= gravity;

                // Check for any close by walls
                processStandardWallCollisions();

                nextIntendedPosition = new Vector3(this.transform.position.x + horizontalSpeed, this.transform.position.y + downwardVelocity, this.transform.position.z + forwardSpeed);
                groundCheck = new Ray(new Vector3(nextIntendedPosition.x, nextIntendedPosition.y, nextIntendedPosition.z), -transform.up);

                // Position the player at the surface of the ground if they may be jumping into it
                bool grounded = Physics.Raycast(groundCheck, out hit, 0.5f);
                if (grounded)
                {
                    if (hit.collider.TryGetComponent(out Transform t))
                    {
                        if (t.GetComponent<SurfaceLogic>().surfaceType != 2)
                        {
                            nextIntendedPosition = new Vector3(nextIntendedPosition.x, nextIntendedPosition.y + (hit.point.y - (nextIntendedPosition.y - 0.5f)), nextIntendedPosition.z);
                        }
                    }
                }

                // Try to prevent the player from entering ceilings
                // If the player hits their head on a ceiling then cancel their upward movement and make them start descending
                ceilingCheck = new Ray(new Vector3(nextIntendedPosition.x, nextIntendedPosition.y - 0.48f, nextIntendedPosition.z), transform.up);
                if (Physics.Raycast(ceilingCheck, out hit, 0.5f))
                {
                    if (hit.collider.TryGetComponent(out Transform t))
                    {
                        if (t.GetComponent<SurfaceLogic>().surfaceType == 2) // ceiling surface type
                        {
                            if ((t.gameObject.transform.rotation.x == 270) && !grounded)
                            {
                                this.transform.position = new Vector3(nextIntendedPosition.x, hit.point.y, nextIntendedPosition.z);
                            }
                            if (grounded)
                            {
                                movingSpeed = 0f;
                                strafingSpeed = 0f;
                            }
                            downwardVelocity = 0;
                        }
                        else
                        {
                            this.transform.position = new Vector3(nextIntendedPosition.x, nextIntendedPosition.y, nextIntendedPosition.z);
                        }
                    }
                }
                else
                {
                    this.transform.position = new Vector3(nextIntendedPosition.x, nextIntendedPosition.y, nextIntendedPosition.z);
                }

                // Make the player start descending downward
                if (downwardVelocity <= 0f)
                {
                    playState = 2;
                }

                break;
            case 2: // descending (The player is falling down through the air)

                spiderAnimationPlayer.cueAnimEndWalking = true;

                webReelingLimitReached = false;

                // Accellerate the player downward until they reach critical velocity
                downwardVelocity -= gravity;
                if (downwardVelocity < -0.25f)
                {
                    downwardVelocity = -0.25f;
                }

                // Check for any close by walls
                processStandardWallCollisions();

                groundCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y, this.transform.position.z), -transform.up);


                if (Physics.Raycast(groundCheck, out hit, downwardVelocity + 0.5f))
                // If the player is falling but touches ground land them at the ground's height and ground their movement
                {
                    if (hit.collider.TryGetComponent(out Transform t))
                    {
                        // Try to prevent the player from entering ceilings
                        if (t.GetComponent<SurfaceLogic>().surfaceType == 2) // ceiling surface type
                        {
                            this.transform.position = new Vector3(this.transform.position.x, this.transform.position.y + downwardVelocity, this.transform.position.z);
                        }
                        else
                        {
                            this.transform.position = new Vector3(this.transform.position.x + horizontalSpeed, hit.point.y + 0.5f, this.transform.position.z + forwardSpeed);
                            downwardVelocity = 0f;
                            playState = 0;
                        }
                    }
                }
                else
                // If the player is still in the air away from any ground keep them falling downward
                {
                    nextIntendedPosition = new Vector3(this.transform.position.x + horizontalSpeed, this.transform.position.y + downwardVelocity, this.transform.position.z + forwardSpeed);

                    ceilingCheck = new Ray(new Vector3(nextIntendedPosition.x, nextIntendedPosition.y - 0.48f, nextIntendedPosition.z), transform.up);
                    if (Physics.Raycast(ceilingCheck, out hit, 0.5f))
                    {
                        if (hit.collider.TryGetComponent(out Transform t))
                        {
                            // Try to prevent the player from entering ceilings
                            if ((t.GetComponent<SurfaceLogic>().surfaceType == 2) && (t.gameObject.transform.rotation.x != 270) && (hit.point.y > nextIntendedPosition.y))
                            {
                                this.transform.position = new Vector3(this.transform.position.x, this.transform.position.y, this.transform.position.z);
                            }
                            else
                            {
                                this.transform.position = new Vector3(nextIntendedPosition.x, nextIntendedPosition.y, nextIntendedPosition.z);
                            }
                        }
                    }
                    else
                    {
                        this.transform.position = new Vector3(nextIntendedPosition.x, nextIntendedPosition.y, nextIntendedPosition.z);
                    }
                }
                break;
            case 3: // standstill grapple (The player has latched their web grapple onto a surface while standing still)

                spiderAnimationPlayer.cueAnimEndWalking = true;

                webGrappleCanJump = true;
                swingingReelBufferTimer = 100;

                // Let the player pull their web grapple connection out of the current grapple hit point to end their action
                if (Input.GetMouseButton(1) && !rightMouseActive)
                {
                    grappleSurface.GetComponent<SurfaceLogic>().eventPlayerWebGrappleLinePulled();
                    camera.GetComponent<MouseAimCamera>().locked = false;
                    webGrappleRetracting = true;
                    playState = 0;
                }

                // Enter the player into the reeling action and start closing the distance between them and the grapple point on their input
                if (Input.GetKey(KeyCode.Space) && !webGrappleRetracting && !grappleSurface.GetComponent<SurfaceLogic>().forbidPlayerStandardReeling)
                {
                    grappleDistance = Vector3.Distance(grappleStart, grapplePivot);

                    if ((!grappleSurface.GetComponent<SurfaceLogic>().limitReelLineMinDistance) || (grappleSurface.GetComponent<SurfaceLogic>().limitReelLineMinDistance && (grappleDistance > grappleSurface.GetComponent<SurfaceLogic>().maxPreventReelingLineDistance)))
                    {
                        playState = 6;

                        Vector3 pivotOriginOffset = new Vector3(grapplePivot.x - grappleStart.x, grapplePivot.y - grappleStart.y, grapplePivot.z - grappleStart.z);
                        grapplePivotLateralAngle = Mathf.Atan2(pivotOriginOffset.z, pivotOriginOffset.x) * Mathf.Rad2Deg;
                        float pivotLateralDistance = Mathf.Sqrt((pivotOriginOffset.x * pivotOriginOffset.x) + (pivotOriginOffset.z * pivotOriginOffset.z));
                        grapplePivotVerticalAngle = Mathf.Atan2(pivotOriginOffset.y, pivotLateralDistance) * Mathf.Rad2Deg;

                        reelingSpeed = 0;
                    }
                }

                break;
            case 4: // ascending grapple (The player has latched their web grapple onto a surface while rising in the air)

                spiderAnimationPlayer.cueAnimEndWalking = true;

                // Accellerate the player downward at a constant rate
                downwardVelocity -= gravity;
                swingingReelBufferTimer = 100;

                movingSpeed = 0;
                strafingSpeed = 0;
                flankingSpeed = 0;
                forwardSpeed = 0;
                horizontalSpeed = 0;

                // Check for any close by walls
                if (processStandardWallCollisions() == 1)
                {
                    grappleActionInterrupted = true;
                    camera.GetComponent<MouseAimCamera>().locked = false;
                    webGrappleRetracting = true;
                    playState = 1;
                }

                nextIntendedPosition = new Vector3(this.transform.position.x + horizontalSpeed, this.transform.position.y + downwardVelocity, this.transform.position.z + forwardSpeed);
                groundCheck = new Ray(new Vector3(nextIntendedPosition.x, nextIntendedPosition.y, nextIntendedPosition.z), -transform.up);

                // Position the player at the surface of the ground if they may be jumping into it
                bool groundedGrapple = Physics.Raycast(groundCheck, out hit, 0.5f);
                if (groundedGrapple)
                {
                    if (hit.collider.TryGetComponent(out Transform t))
                    {
                        if (t.GetComponent<SurfaceLogic>().surfaceType != 2)
                        {
                            nextIntendedPosition = new Vector3(nextIntendedPosition.x, nextIntendedPosition.y + (hit.point.y - (nextIntendedPosition.y - 0.5f)), nextIntendedPosition.z);
                            if (downwardVelocity <= 0f)
                            {
                                grappleActionInterrupted = true;
                                camera.GetComponent<MouseAimCamera>().locked = false;
                                webGrappleRetracting = true;
                            }
                        }
                    }
                }

                ceilingCheck = new Ray(new Vector3(nextIntendedPosition.x, nextIntendedPosition.y - 0.48f, nextIntendedPosition.z), transform.up);
                if (Physics.Raycast(ceilingCheck, out hit, 0.5f))
                // Try to prevent the player from entering ceilings
                {
                    if (hit.collider.TryGetComponent(out Transform t))
                    {
                        if (t.GetComponent<SurfaceLogic>().surfaceType == 2) // ceiling surface type
                        {
                            if ((t.gameObject.transform.rotation.x == 270) && !groundedGrapple)
                            {
                                this.transform.position = new Vector3(nextIntendedPosition.x, hit.point.y, nextIntendedPosition.z);
                            }
                            if (groundedGrapple)
                            {
                                grappleActionInterrupted = true;
                                camera.GetComponent<MouseAimCamera>().locked = false;
                                webGrappleRetracting = true;
                            }
                            downwardVelocity = 0;
                        }
                        else
                        {
                            this.transform.position = new Vector3(nextIntendedPosition.x, nextIntendedPosition.y, nextIntendedPosition.z);
                        }
                    }
                }
                else
                {
                    this.transform.position = new Vector3(nextIntendedPosition.x, nextIntendedPosition.y, nextIntendedPosition.z);
                }

                // Let the player pull their web grapple connection out of the current grapple hit point to end their action prematurely
                if (Input.GetMouseButton(1) && !rightMouseActive)
                {
                    grappleSurface.GetComponent<SurfaceLogic>().eventPlayerWebGrappleLinePulled();
                    camera.GetComponent<MouseAimCamera>().locked = false;
                    webGrappleRetracting = true;
                    playState = 1;
                }

                if (downwardVelocity <= 0f)
                {
                    if ((this.transform.position.y - 0.12f) <= grapplePivot.y)
                    // If the player starts falling but is lower than the grapple point then try to transition their grapple movement to a web swing
                    {
                        if (!webGrappleRetracting)
                        {
                            if (!grappleSurface.GetComponent<SurfaceLogic>().forbidPlayerSwinging)
                            {
                                playState = 9;
                                grappleStart = new Vector3(this.transform.position.x, this.transform.position.y - 0.12f, this.transform.position.z);
                                grappleDistance = Vector3.Distance(grappleStart, grapplePivot);

                                if (grappleSurface.GetComponent<SurfaceLogic>().limitReelLineMinDistance && (grappleDistance <= grappleSurface.GetComponent<SurfaceLogic>().maxPreventReelingLineDistance))
                                {
                                    webReelingLimitReached = true;
                                }

                                Vector3 pivotOriginOffset = new Vector3(grapplePivot.x - grappleStart.x, grapplePivot.y - grappleStart.y, grapplePivot.z - grappleStart.z);
                                grapplePivotLateralAngle = Mathf.Atan2(pivotOriginOffset.z, pivotOriginOffset.x) * Mathf.Rad2Deg;
                                float pivotLateralDistance = Mathf.Sqrt((pivotOriginOffset.x * pivotOriginOffset.x) + (pivotOriginOffset.z * pivotOriginOffset.z));
                                grapplePivotVerticalAngle = Mathf.Atan2(pivotOriginOffset.y, pivotLateralDistance) * Mathf.Rad2Deg;

                                swingingBaseSpeed = 0f;
                                swingingArcSpeed = 0f;
                                swingingLeanSpeed = 0f;
                                swingingState = 0;

                                reelingSpeed = 0;
                            }
                            else
                            {
                                swingForbidden = true;
                            }
                        }
                        else
                        {
                            if (groundedGrapple)
                            {
                                playState = 0;
                            }
                            else
                            {
                                playState = 2;
                            }
                        }
                    }
                    else
                    // If the player starts falling but is higher than the grapple point then try to transition their grapple movement to a descending grapple
                    {
                        if (!webGrappleRetracting)
                        {
                            playState = 5;
                            grappleStart = new Vector3(this.transform.position.x, this.transform.position.y - 0.12f, this.transform.position.z);
                        }
                        else
                        {
                            if (groundedGrapple)
                            {
                                playState = 0;
                            }
                            else
                            {
                                playState = 2;
                            }
                        }
                    }
                }

                // Enter the player into the reeling action and start closing the distance between them and the grapple point on their input
                if (Input.GetKey(KeyCode.Space) && !webGrappleRetracting && !grappleSurface.GetComponent<SurfaceLogic>().forbidPlayerStandardReeling)
                {
                    grappleStart = new Vector3(this.transform.position.x, this.transform.position.y - 0.12f, this.transform.position.z);
                    grappleDistance = Vector3.Distance(grappleStart, grapplePivot);

                    if ((!grappleSurface.GetComponent<SurfaceLogic>().limitReelLineMinDistance) || (grappleSurface.GetComponent<SurfaceLogic>().limitReelLineMinDistance && (grappleDistance > grappleSurface.GetComponent<SurfaceLogic>().maxPreventReelingLineDistance)))
                    {
                        playState = 6;

                        Vector3 pivotOriginOffset = new Vector3(grapplePivot.x - grappleStart.x, grapplePivot.y - grappleStart.y, grapplePivot.z - grappleStart.z);
                        grapplePivotLateralAngle = Mathf.Atan2(pivotOriginOffset.z, pivotOriginOffset.x) * Mathf.Rad2Deg;
                        float pivotLateralDistance = Mathf.Sqrt((pivotOriginOffset.x * pivotOriginOffset.x) + (pivotOriginOffset.z * pivotOriginOffset.z));
                        grapplePivotVerticalAngle = Mathf.Atan2(pivotOriginOffset.y, pivotLateralDistance) * Mathf.Rad2Deg;

                        reelingSpeed = 0;
                    }
                    else if (swingForbidden)
                    {
                        grappleActionInterrupted = true;
                        playState = 2;
                        camera.GetComponent<MouseAimCamera>().locked = false;
                        webGrappleRetracting = true;
                    }
                }
                else if (swingForbidden)
                {
                    grappleActionInterrupted = true;
                    playState = 2;
                    camera.GetComponent<MouseAimCamera>().locked = false;
                    webGrappleRetracting = true;
                }

                if (grappleActionInterrupted)
                {
                    grappleSurface.GetComponent<SurfaceLogic>().eventPlayerWebGrappleLineBroke();
                }

                break;
            case 5: // descending grapple (The player has latched their web grapple onto a surface while falling down through the air)

                spiderAnimationPlayer.cueAnimEndWalking = true;

                swingingReelBufferTimer = 100;

                movingSpeed = 0;
                strafingSpeed = 0;
                flankingSpeed = 0;
                forwardSpeed = 0;
                horizontalSpeed = 0;

                // Accellerate the player downward until they reach critical velocity
                downwardVelocity -= gravity;
                if (downwardVelocity < -0.25f)
                {
                    downwardVelocity = -0.25f;
                }

                // Check for any close by walls
                if (processStandardWallCollisions() == 1)
                {
                    grappleActionInterrupted = true;
                    camera.GetComponent<MouseAimCamera>().locked = false;
                    webGrappleRetracting = true;
                    playState = 2;
                }

                groundCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y, this.transform.position.z), -transform.up);

                if (Physics.Raycast(groundCheck, out hit, downwardVelocity + 0.5f))
                // If the player is falling but touches ground land them at the ground's height and ground their movement
                {
                    if (hit.collider.TryGetComponent(out Transform t))
                    {
                        // Try to prevent the player from entering ceilings
                        if (t.GetComponent<SurfaceLogic>().surfaceType == 2) // ceiling surface type
                        {
                            nextIntendedPosition = new Vector3(this.transform.position.x, this.transform.position.y + downwardVelocity, this.transform.position.z);
                        }
                        else
                        {
                            grappleActionInterrupted = true;
                            this.transform.position = new Vector3(this.transform.position.x + horizontalSpeed, hit.point.y + 0.5f, this.transform.position.z + forwardSpeed);
                            downwardVelocity = 0f;
                            camera.GetComponent<MouseAimCamera>().locked = false;
                            webGrappleRetracting = true;
                            playState = 0;
                        }
                    }
                }
                else
                {
                    nextIntendedPosition = new Vector3(this.transform.position.x + horizontalSpeed, this.transform.position.y + downwardVelocity, this.transform.position.z + forwardSpeed);

                    // Try to prevent the player from entering ceilings
                    ceilingCheck = new Ray(new Vector3(nextIntendedPosition.x, nextIntendedPosition.y - 0.48f, nextIntendedPosition.z), transform.up);
                    if (Physics.Raycast(ceilingCheck, out hit, 0.5f))
                    {
                        if (hit.collider.TryGetComponent(out Transform t))
                        {
                            if ((t.GetComponent<SurfaceLogic>().surfaceType == 2) && (t.gameObject.transform.rotation.x != 270) && (hit.point.y > nextIntendedPosition.y))
                            {
                                nextIntendedPosition = new Vector3(this.transform.position.x, this.transform.position.y + downwardVelocity, this.transform.position.z);
                            }
                        }
                    }
                }

                // Let the player pull their web grapple connection out of the current grapple hit point to end their action prematurely
                if (Input.GetMouseButton(1) && !rightMouseActive && !webGrappleRetracting)
                {
                    grappleSurface.GetComponent<SurfaceLogic>().eventPlayerWebGrappleLinePulled();
                    camera.GetComponent<MouseAimCamera>().locked = false;
                    webGrappleRetracting = true;
                    playState = 2;
                }

                if (!webGrappleRetracting)
                {
                    if ((nextIntendedPosition.y - 0.12f) <= grapplePivot.y)
                    // If the player is falling but is lower than the grapple point then try to transition their grapple movement to a web swing
                    {
                        if (!grappleSurface.GetComponent<SurfaceLogic>().forbidPlayerSwinging)
                        {
                            if (grappleStart.y > grapplePivot.y)
                            {
                                this.transform.position = new Vector3(nextIntendedPosition.x, grapplePivot.y + 0.12f, nextIntendedPosition.z);
                            }
                            else
                            {
                                this.transform.position = new Vector3(nextIntendedPosition.x, this.transform.position.y, nextIntendedPosition.z);
                            }
                            playState = 9;
                            grappleStart = new Vector3(this.transform.position.x, this.transform.position.y - 0.12f, this.transform.position.z);
                            grappleDistance = Vector3.Distance(grappleStart, grapplePivot);

                            if (grappleSurface.GetComponent<SurfaceLogic>().limitReelLineMinDistance && (grappleDistance <= grappleSurface.GetComponent<SurfaceLogic>().maxPreventReelingLineDistance))
                            {
                                webReelingLimitReached = true;
                            }

                            Vector3 pivotOriginOffset = new Vector3(grapplePivot.x - grappleStart.x, grapplePivot.y - grappleStart.y, grapplePivot.z - grappleStart.z);
                            grapplePivotLateralAngle = Mathf.Atan2(pivotOriginOffset.z, pivotOriginOffset.x) * Mathf.Rad2Deg;
                            float pivotLateralDistance = Mathf.Sqrt((pivotOriginOffset.x * pivotOriginOffset.x) + (pivotOriginOffset.z * pivotOriginOffset.z));
                            grapplePivotVerticalAngle = Mathf.Atan2(pivotOriginOffset.y, pivotLateralDistance) * Mathf.Rad2Deg;

                            if (downwardVelocity < -0.025f)
                            {
                                swingingBaseSpeed = 100f;
                            }
                            else
                            {
                                swingingBaseSpeed = 100f * (Mathf.Abs(downwardVelocity) / 0.025f);
                            }
                            if (downwardVelocity < -0.075f)
                            {
                                swingingArcSpeed = 200f;
                            }
                            else
                            {
                                if (downwardVelocity < -0.025f)
                                {
                                    swingingArcSpeed = 100f * ((Mathf.Abs(downwardVelocity) - 0.025f) / 0.025f);
                                }
                                else
                                {
                                    swingingArcSpeed = 0f;
                                }
                            }
                            swingingLeanSpeed = 0f;
                            swingingState = 0;

                            reelingSpeed = 0;
                        }
                        else
                        {
                            swingForbidden = true;
                        }
                    }
                    else
                    {
                        this.transform.position = nextIntendedPosition;
                    }
                }

                // Enter the player into the reeling action and start closing the distance between them and the grapple point on their input
                if (Input.GetKey(KeyCode.Space) && !webGrappleRetracting && !webReelingLimitReached && !grappleSurface.GetComponent<SurfaceLogic>().forbidPlayerStandardReeling)
                {
                    grappleStart = new Vector3(this.transform.position.x, this.transform.position.y - 0.12f, this.transform.position.z);
                    grappleDistance = Vector3.Distance(grappleStart, grapplePivot);

                    if ((!grappleSurface.GetComponent<SurfaceLogic>().limitReelLineMinDistance) || (grappleSurface.GetComponent<SurfaceLogic>().limitReelLineMinDistance && (grappleDistance > grappleSurface.GetComponent<SurfaceLogic>().maxPreventReelingLineDistance)))
                    {
                        playState = 6;

                        Vector3 pivotOriginOffset = new Vector3(grapplePivot.x - grappleStart.x, grapplePivot.y - grappleStart.y, grapplePivot.z - grappleStart.z);
                        grapplePivotLateralAngle = Mathf.Atan2(pivotOriginOffset.z, pivotOriginOffset.x) * Mathf.Rad2Deg;
                        float pivotLateralDistance = Mathf.Sqrt((pivotOriginOffset.x * pivotOriginOffset.x) + (pivotOriginOffset.z * pivotOriginOffset.z));
                        grapplePivotVerticalAngle = Mathf.Atan2(pivotOriginOffset.y, pivotLateralDistance) * Mathf.Rad2Deg;

                        reelingSpeed = 0;
                    }
                    else
                    {
                        webReelingLimitReached = true;
                        if (swingForbidden)
                        {
                            grappleActionInterrupted = true;
                            playState = 2;
                            camera.GetComponent<MouseAimCamera>().locked = false;
                            webGrappleRetracting = true;
                        }
                    }
                }
                else if (swingForbidden)
                {
                    grappleActionInterrupted = true;
                    playState = 2;
                    camera.GetComponent<MouseAimCamera>().locked = false;
                    webGrappleRetracting = true;
                }

                if (grappleActionInterrupted)
                {
                    grappleSurface.GetComponent<SurfaceLogic>().eventPlayerWebGrappleLineBroke();
                }

                break;
            case 6: // reeling (The player is reeling in their web grapple line and closing the distance between themself and the current grapple hit point)

                spiderAnimationPlayer.cueAnimEndWalking = true;

                downwardVelocity = 0f;

                movingSpeed = 0;
                strafingSpeed = 0;
                flankingSpeed = 0;
                forwardSpeed = 0;
                horizontalSpeed = 0;

                // Check for any close by walls
                if (processStandardWallCollisions() == 1)
                {
                    grappleActionInterrupted = true;
                    camera.GetComponent<MouseAimCamera>().locked = false;
                    webGrappleRetracting = true;
                    playState = 2;
                }

                groundCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y, this.transform.position.z), -transform.up);

                if (Physics.Raycast(groundCheck, out hit, downwardVelocity + 0.48f))
                // If the player is falling but touches ground land them at the ground's height and ground their movement
                {
                    if (hit.collider.TryGetComponent(out Transform t))
                    {
                        if (t.GetComponent<SurfaceLogic>().surfaceType != 2)
                        {
                            grappleActionInterrupted = true;
                            this.transform.position = new Vector3(this.transform.position.x + horizontalSpeed, hit.point.y + 0.5f, this.transform.position.z + forwardSpeed);
                            camera.GetComponent<MouseAimCamera>().locked = false;
                            webGrappleRetracting = true;
                            playState = 0;
                            if (reelingSpeed >= 0.0425f)
                            {
                                movingSpeed = 0.0425f;
                            }
                        }
                    }
                }

                nextIntendedPosition = new Vector3(this.transform.position.x + horizontalSpeed, this.transform.position.y + downwardVelocity, this.transform.position.z + forwardSpeed);
                ceilingCheck = new Ray(new Vector3(nextIntendedPosition.x, nextIntendedPosition.y - 0.48f, nextIntendedPosition.z), transform.up);

                // Try to prevent the player from entering ceilings
                if (Physics.Raycast(ceilingCheck, out hit, 0.5f))
                {
                    if (hit.collider.TryGetComponent(out Transform t))
                    {
                        if (t.GetComponent<SurfaceLogic>().surfaceType == 2) // ceiling surface type
                        {
                            grappleActionInterrupted = true;
                            camera.GetComponent<MouseAimCamera>().locked = false;
                            webGrappleRetracting = true;
                            playState = 2;
                            if ((reelingSpeed >= 0.0425f) && (t.gameObject.transform.rotation.x == 270))
                            {
                                movingSpeed = 0.0425f;
                            }
                        }
                    }
                }

                // Let the player pull their web grapple connection out of the current grapple hit point to end their action prematurely
                if (Input.GetMouseButton(1) && !rightMouseActive && !webGrappleRetracting)
                {
                    grappleSurface.GetComponent<SurfaceLogic>().eventPlayerWebGrappleLinePulled();
                    camera.GetComponent<MouseAimCamera>().locked = false;
                    webGrappleRetracting = true;
                    if (reelingSpeed >= 0.0425f)
                    {
                        movingSpeed = 0.085f;
                        if (webGrappleCanJump)
                        {
                            spiderAnimationPlayer.cueAnimJumping = true;
                            downwardVelocity = 0.055f;
                            playState = 1;
                            webGrappleCanJump = false;
                        }
                        else
                        {
                            playState = 2;
                        }
                    }
                    else
                    {
                        playState = 2;
                    }
                }

                nextIntendedPosition = new Vector3(grapplePivot.x - ((Mathf.Cos(grapplePivotLateralAngle * toDegrees) * grappleDistance) * Mathf.Abs(Mathf.Cos(grapplePivotVerticalAngle * toDegrees))), (grapplePivot.y + 0.12f) - (Mathf.Sin(grapplePivotVerticalAngle * toDegrees) * grappleDistance), grapplePivot.z - ((Mathf.Sin(grapplePivotLateralAngle * toDegrees) * grappleDistance) * Mathf.Abs(Mathf.Cos(grapplePivotVerticalAngle * toDegrees))));

                if (!webGrappleRetracting)
                {
                    // Move the player in the front direction they're reeling
                    if (reelingOffset == 0 && reelingSpeed != 0)
                    {
                        reelingSpeed -= 0.0025f * Mathf.Sign(reelingSpeed);
                    }
                    else
                    {
                        reelingSpeed += reelingOffset;
                    }

                    if (Mathf.Abs(reelingSpeed) < 0.0001f)
                    {
                        reelingSpeed = 0f;
                    }

                    // Cap the player's reeling speed
                    if (reelingSpeed > 0.1275f)
                    {
                        reelingSpeed = 0.1275f;
                    }
                    if (reelingSpeed < -0.1275f)
                    {
                        reelingSpeed = -0.1275f;
                    }

                    grappleDistance -= reelingSpeed;

                    if (grappleSurface.GetComponent<SurfaceLogic>().limitReelLineMinDistance && (grappleDistance <= grappleSurface.GetComponent<SurfaceLogic>().maxPreventReelingLineDistance))
                    {
                        grappleDistance = grappleSurface.GetComponent<SurfaceLogic>().maxPreventReelingLineDistance;
                        reelingSpeed = 0f;
                        webReelingLimitReached = true;
                    }

                    if (grappleDistance > 0)
                    {
                        if ((!Input.GetKey(KeyCode.Space)) || webReelingLimitReached)
                        // If the player still has some distance in their web grapple line but has stopped reeling it in then try to transition their grapple movement to a web swing
                        {
                            grappleStart = new Vector3(this.transform.position.x, this.transform.position.y - 0.12f, this.transform.position.z);

                            if (grappleStart.y > grapplePivot.y)
                            {
                                playState = 5;
                            }
                            else
                            {
                                if (!grappleSurface.GetComponent<SurfaceLogic>().forbidPlayerSwinging)
                                {
                                    playState = 9;
                                    grappleStart = new Vector3(this.transform.position.x, this.transform.position.y - 0.12f, this.transform.position.z);
                                    grappleDistance = Vector3.Distance(grappleStart, grapplePivot);

                                    Vector3 pivotOriginOffset = new Vector3(grapplePivot.x - grappleStart.x, grapplePivot.y - grappleStart.y, grapplePivot.z - grappleStart.z);
                                    grapplePivotLateralAngle = Mathf.Atan2(pivotOriginOffset.z, pivotOriginOffset.x) * Mathf.Rad2Deg;
                                    float pivotLateralDistance = Mathf.Sqrt((pivotOriginOffset.x * pivotOriginOffset.x) + (pivotOriginOffset.z * pivotOriginOffset.z));
                                    grapplePivotVerticalAngle = Mathf.Atan2(pivotOriginOffset.y, pivotLateralDistance) * Mathf.Rad2Deg;

                                    swingingBaseSpeed = 0f;
                                    swingingArcSpeed = 0f;
                                    swingingLeanSpeed = 0f;
                                    swingingState = 0;
                                }
                                else
                                {
                                    grappleActionInterrupted = true;
                                    playState = 2;
                                    camera.GetComponent<MouseAimCamera>().locked = false;
                                    webGrappleRetracting = true;
                                }
                            }
                        }
                    }
                    else
                    // If the player has reeled in their grapple line as much as it can be reeled in then lock their position to the grapple hit point
                    {
                        grappleDistance = 0;
                        reelingSpeed = 0;
                        if (!grappleSurface.GetComponent<SurfaceLogic>().forbidPlayerFullReelIn)
                        {
                            playState = 7;
                            if (grappleSurface.GetComponent<SurfaceLogic>().forbidPlayerGrappleInFullReelIn)
                            {
                                forbidReeledInWebGrappling = true;
                            }
                            grappleSecondarySurface = grappleSurface;

                            Destroy(grappleLine1);
                            webGrappleActive = false;

                            grappleWebLineStart = new Vector3(nextIntendedPosition.x + (Mathf.Sin((facingAngle + 180) * toDegrees) * 0.43f), nextIntendedPosition.y - 0.12f, nextIntendedPosition.z + (Mathf.Cos((facingAngle + 180) * toDegrees) * 0.43f));
                            grappleWebLinePivot2 = grappleWebLinePivot1;
                            grappleLine2 = Instantiate(webGrappleLine, grappleWebLineStart, this.transform.rotation);
                            positionWebGrappleLine(grappleWebLineStart, grappleWebLinePivot2, grappleLine2, 1f);
                        }
                        else
                        {
                            grappleActionInterrupted = true;
                            playState = 2;
                            webGrappleRetracting = true;
                        }

                        camera.GetComponent<MouseAimCamera>().locked = false;
                    }

                    this.transform.position = nextIntendedPosition;
                }

                if (grappleActionInterrupted)
                {
                    grappleSurface.GetComponent<SurfaceLogic>().eventPlayerWebGrappleLineBroke();
                }

                break;
            case 7: // reeled in (The player has completely closed the distance between themself and the current grapple hit point and is stationary at the grapple hit point)

                spiderAnimationPlayer.cueAnimEndWalking = true;

                webGrappleCanJump = true;
                swingingReelBufferTimer = 100;

                // Position the secondary grapple line
                grappleWebLineStart = new Vector3(this.transform.position.x + (Mathf.Sin((facingAngle + 180) * toDegrees) * 0.43f), this.transform.position.y - 0.12f, this.transform.position.z + (Mathf.Cos((facingAngle + 180) * toDegrees) * 0.43f));
                positionWebGrappleLine(grappleWebLineStart, grappleWebLinePivot2, grappleLine2, 1f);

                // Let the player pull their web grapple connection out of the current grapple hit point to end their action
                if (Input.GetMouseButton(1) && !rightMouseActive && !webGrappleRetracting)
                {
                    grappleSecondarySurface.GetComponent<SurfaceLogic>().eventPlayerWebGrappleLinePulled();
                    Destroy(grappleLine2);
                    forbidReeledInWebGrappling = false;

                    grappleWebLinePivot1 = grappleWebLinePivot2;
                    grappleLine1 = Instantiate(webGrappleLine, grappleWebLineStart, this.transform.rotation);
                    positionWebGrappleLine(grappleWebLineStart, grappleWebLinePivot1, grappleLine1, 1f);

                    webGrappleActive = true;
                    webGrappleRetracting = true;

                    if (Input.GetKey(KeyCode.Space))
                    {
                        spiderAnimationPlayer.cueAnimJumping = true;
                        downwardVelocity = 0.055f;
                        playState = 1;
                    }
                    else
                    {
                        playState = 2;
                    }
                }

                break;
            case 8: // reeled in grapple (The player has latched their web grapple onto a surface while stationary at the initial grapple hit point)

                spiderAnimationPlayer.cueAnimEndWalking = true;

                swingingReelBufferTimer = 100;

                // Let the player pull their web grapple connection out of the current grapple hit point to end their action
                if (Input.GetMouseButton(1) && !rightMouseActive)
                {
                    grappleSurface.GetComponent<SurfaceLogic>().eventPlayerWebGrappleLinePulled();
                    camera.GetComponent<MouseAimCamera>().locked = false;
                    webGrappleRetracting = true;
                    playState = 7;
                }

                // Enter the player into the reeling action and start closing the distance between them and the grapple point on their input
                if (Input.GetKey(KeyCode.Space) && !webGrappleRetracting)
                {
                    Destroy(grappleLine2);

                    grappleStart = new Vector3(this.transform.position.x, this.transform.position.y - 0.12f, this.transform.position.z);
                    grappleDistance = Vector3.Distance(grappleStart, grapplePivot);
                    if (((!grappleSurface.GetComponent<SurfaceLogic>().limitReelLineMinDistance) || (grappleSurface.GetComponent<SurfaceLogic>().limitReelLineMinDistance && (grappleDistance > grappleSurface.GetComponent<SurfaceLogic>().maxPreventReelingLineDistance))) && !grappleSurface.GetComponent<SurfaceLogic>().forbidPlayerStandardReeling)
                    {
                        playState = 6;

                        Vector3 pivotOriginOffset = new Vector3(grapplePivot.x - grappleStart.x, grapplePivot.y - grappleStart.y, grapplePivot.z - grappleStart.z);
                        grapplePivotLateralAngle = Mathf.Atan2(pivotOriginOffset.z, pivotOriginOffset.x) * Mathf.Rad2Deg;
                        float pivotLateralDistance = Mathf.Sqrt((pivotOriginOffset.x * pivotOriginOffset.x) + (pivotOriginOffset.z * pivotOriginOffset.z));
                        grapplePivotVerticalAngle = Mathf.Atan2(pivotOriginOffset.y, pivotLateralDistance) * Mathf.Rad2Deg;

                        reelingSpeed = 0;
                    }
                    else
                    {
                        if (grappleStart.y > grapplePivot.y)
                        {
                            playState = 5;
                        }
                        else
                        {
                            if (!grappleSurface.GetComponent<SurfaceLogic>().forbidPlayerSwinging)
                            {
                                playState = 9;
                                grappleStart = new Vector3(this.transform.position.x, this.transform.position.y - 0.12f, this.transform.position.z);
                                grappleDistance = Vector3.Distance(grappleStart, grapplePivot);

                                webReelingLimitReached = true;

                                Vector3 pivotOriginOffset = new Vector3(grapplePivot.x - grappleStart.x, grapplePivot.y - grappleStart.y, grapplePivot.z - grappleStart.z);
                                grapplePivotLateralAngle = Mathf.Atan2(pivotOriginOffset.z, pivotOriginOffset.x) * Mathf.Rad2Deg;
                                float pivotLateralDistance = Mathf.Sqrt((pivotOriginOffset.x * pivotOriginOffset.x) + (pivotOriginOffset.z * pivotOriginOffset.z));
                                grapplePivotVerticalAngle = Mathf.Atan2(pivotOriginOffset.y, pivotLateralDistance) * Mathf.Rad2Deg;

                                swingingBaseSpeed = 0f;
                                swingingArcSpeed = 0f;
                                swingingLeanSpeed = 0f;
                                swingingState = 0;

                                reelingSpeed = 0;
                            }
                            else
                            {
                                grappleActionInterrupted = true;
                                playState = 2;
                                camera.GetComponent<MouseAimCamera>().locked = false;
                                webGrappleRetracting = true;
                            }
                        }
                    }
                }

                if (grappleActionInterrupted)
                {
                    grappleSurface.GetComponent<SurfaceLogic>().eventPlayerWebGrappleLineBroke();
                }

                break;
            case 9: // swinging (The player is swinging through the air on their web grapple line in an arcing motion)

                spiderAnimationPlayer.cueAnimEndWalking = true;

                downwardVelocity = 0f;

                movingSpeed = 0;
                strafingSpeed = 0;
                flankingSpeed = 0;
                forwardSpeed = 0;
                horizontalSpeed = 0;

                // Check for any close by walls
                if (processStandardWallCollisions() == 1)
                {
                    grappleActionInterrupted = true;
                    camera.GetComponent<MouseAimCamera>().locked = false;
                    webGrappleRetracting = true;
                    playState = 2;
                }

                groundCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y, this.transform.position.z), -transform.up);

                if (Physics.Raycast(groundCheck, out hit, downwardVelocity + 0.5f))
                // If the player is falling but touches ground land them at the ground's height and ground their movement
                {
                    if (hit.collider.TryGetComponent(out Transform t))
                    {
                        if (t.GetComponent<SurfaceLogic>().surfaceType != 2)
                        {
                            grappleActionInterrupted = true;
                            this.transform.position = new Vector3(this.transform.position.x + horizontalSpeed, hit.point.y + 0.5f, this.transform.position.z + forwardSpeed);
                            camera.GetComponent<MouseAimCamera>().locked = false;
                            webGrappleRetracting = true;
                            playState = 0;
                            if (Mathf.Abs(swingingArcSpeed) >= 100f)
                            {
                                movingSpeed = 0.0425f * Mathf.Sign(swingingArcSpeed);
                            }
                        }
                    }
                }

                nextIntendedPosition = new Vector3(this.transform.position.x + horizontalSpeed, this.transform.position.y + downwardVelocity, this.transform.position.z + forwardSpeed);
                ceilingCheck = new Ray(new Vector3(nextIntendedPosition.x, nextIntendedPosition.y - 0.48f, nextIntendedPosition.z), transform.up);

                // Try to prevent the player from entering ceilings
                if (Physics.Raycast(ceilingCheck, out hit, 0.5f))
                {
                    if (hit.collider.TryGetComponent(out Transform t))
                    {
                        if (t.GetComponent<SurfaceLogic>().surfaceType == 2) // ceiling surface type
                        {
                            grappleActionInterrupted = true;
                            camera.GetComponent<MouseAimCamera>().locked = false;
                            webGrappleRetracting = true;
                            playState = 2;
                            if ((Mathf.Abs(swingingArcSpeed) >= 100f) && (t.gameObject.transform.rotation.x == 270))
                            {
                                movingSpeed = 0.0425f * Mathf.Sign(swingingArcSpeed);
                            }
                        }
                    }
                }

                // Let the player pull their web grapple connection out of the current grapple hit point to end their action prematurely
                if (Input.GetMouseButton(1) && !rightMouseActive && !webGrappleRetracting)
                {
                    grappleSurface.GetComponent<SurfaceLogic>().eventPlayerWebGrappleLinePulled();
                    camera.GetComponent<MouseAimCamera>().locked = false;
                    webGrappleRetracting = true;
                    if (Input.GetKey(KeyCode.Space))
                    {
                        spiderAnimationPlayer.cueAnimJumping = true;
                        downwardVelocity = 0.055f;
                        playState = 1;
                    }
                    else
                    {
                        playState = 2;
                    }
                    movingSpeed = 0.085f * (swingingLeanSpeed * 0.01f);
                }


                if (grapplePivotVerticalAngle >= 90f)
                {
                    swingingReelBufferTimer = 0;
                }

                // Allow the player to still transition into a full reel action from a swing if they still have buffer time
                if ((swingingReelBufferTimer > 0) && !webGrappleRetracting && !grappleSurface.GetComponent<SurfaceLogic>().preventReelingInSwingBufferPeriod && !webReelingLimitReached)
                {
                    if (Input.GetKey(KeyCode.Space))
                    {
                        playState = 6;
                        grappleStart = new Vector3(this.transform.position.x, this.transform.position.y - 0.12f, this.transform.position.z);
                        grappleDistance = Vector3.Distance(grappleStart, grapplePivot);

                        Vector3 pivotOriginOffset = new Vector3(grapplePivot.x - grappleStart.x, grapplePivot.y - grappleStart.y, grapplePivot.z - grappleStart.z);
                        grapplePivotLateralAngle = Mathf.Atan2(pivotOriginOffset.z, pivotOriginOffset.x) * Mathf.Rad2Deg;
                        float pivotLateralDistance = Mathf.Sqrt((pivotOriginOffset.x * pivotOriginOffset.x) + (pivotOriginOffset.z * pivotOriginOffset.z));
                        grapplePivotVerticalAngle = Mathf.Atan2(pivotOriginOffset.y, pivotLateralDistance) * Mathf.Rad2Deg;

                        if (grappleSurface.GetComponent<SurfaceLogic>().preventReelingWhileSwinging)
                        {
                            reelingSpeed = 0;
                        }
                    }
                    swingingReelBufferTimer--;
                }

                if (playState == 9)
                {
                    // Move the player in the front direction they're reeling
                    if (reelingOffset == 0 && reelingSpeed != 0)
                    {
                        reelingSpeed -= 0.0025f * Mathf.Sign(reelingSpeed);
                    }
                    else if (Mathf.Abs(reelingSpeed) <= 0.0425f)
                    {
                        reelingSpeed += reelingOffset;
                    }

                    // Limit the player's reeling speed to stabilize to a slow reeling speed or no reeling speed
                    if (reelingSpeed > 0.0425f)
                    {
                        if (Mathf.Abs(reelingSpeed) - 0.0425 < 0.0025)
                        {
                            reelingSpeed = 0.0425f;
                        }
                        else
                        {
                            reelingSpeed -= 0.0025f;
                        }
                    }
                    if (reelingSpeed < -0.0425f)
                    {
                        if (Mathf.Abs(reelingSpeed) - 0.0425 < 0.0025)
                        {
                            reelingSpeed = -0.0425f;
                        }
                        else
                        {
                            reelingSpeed += 0.0025f;
                        }
                    }

                    if (Mathf.Abs(reelingSpeed) < 0.001f)
                    {
                        reelingSpeed = 0f;
                    }
                }

                if (!grappleSurface.GetComponent<SurfaceLogic>().preventReelingWhileSwinging && !webReelingLimitReached)
                {
                    grappleDistance -= reelingSpeed;
                }

                if (!webReelingLimitReached && (grappleSurface.GetComponent<SurfaceLogic>().limitReelLineMinDistance && (grappleDistance <= grappleSurface.GetComponent<SurfaceLogic>().maxPreventReelingLineDistance)))
                {
                    grappleDistance = grappleSurface.GetComponent<SurfaceLogic>().maxPreventReelingLineDistance;
                    reelingSpeed = 0f;
                    webReelingLimitReached = true;
                }

                // Check if the player has reeled in their grapple line as much as it can be reeled in and lock their position to the grapple hit point if needed
                if ((grappleDistance <= 0) && !webGrappleRetracting)
                {
                    grappleDistance = 0;
                    reelingSpeed = 0;
                    if (!grappleSurface.GetComponent<SurfaceLogic>().forbidPlayerFullReelIn)
                    {
                        playState = 7;
                        if (grappleSurface.GetComponent<SurfaceLogic>().forbidPlayerGrappleInFullReelIn)
                        {
                            forbidReeledInWebGrappling = true;
                        }
                        grappleSecondarySurface = grappleSurface;

                        this.transform.position = new Vector3(grapplePivot.x - ((Mathf.Cos(grapplePivotLateralAngle * toDegrees) * grappleDistance) * Mathf.Cos(grapplePivotVerticalAngle * toDegrees)), (grapplePivot.y + 0.12f) - (Mathf.Sin(grapplePivotVerticalAngle * toDegrees) * grappleDistance), grapplePivot.z - ((Mathf.Sin(grapplePivotLateralAngle * toDegrees) * grappleDistance) * Mathf.Cos(grapplePivotVerticalAngle * toDegrees)));

                        Destroy(grappleLine1);
                        webGrappleActive = false;

                        grappleWebLineStart = new Vector3(this.transform.position.x + (Mathf.Sin((facingAngle + 180) * toDegrees) * 0.43f), this.transform.position.y - 0.12f, this.transform.position.z + (Mathf.Cos((facingAngle + 180) * toDegrees) * 0.43f));
                        grappleWebLinePivot2 = grappleWebLinePivot1;
                        grappleLine2 = Instantiate(webGrappleLine, grappleWebLineStart, this.transform.rotation);
                        positionWebGrappleLine(grappleWebLineStart, grappleWebLinePivot2, grappleLine2, 1f);
                    }
                    else
                    {
                        grappleActionInterrupted = true;
                        playState = 2;
                        webGrappleRetracting = true;
                    }

                    camera.GetComponent<MouseAimCamera>().locked = false;
                }

                if (playState == 9)
                {
                    // Move the player in the direction they're leaning relative to their swinging direction
                    if (leaningOffset == 0f && swingingLeanSpeed != 0f)
                    {
                        swingingLeanSpeed -= 1f * Mathf.Sign(swingingLeanSpeed);
                    }
                    else
                    {
                        swingingLeanSpeed += leaningOffset;
                    }

                    if (Mathf.Abs(swingingLeanSpeed) < 0.0001f)
                    {
                        swingingLeanSpeed = 0f;
                    }

                    // Cap the player's leaning speed
                    if (swingingLeanSpeed > 100f)
                    {
                        swingingLeanSpeed = 100f;
                    }
                    if (swingingLeanSpeed < -100f)
                    {
                        swingingLeanSpeed = -100f;
                    }

                    // Model the arcing motion for the player to allow them to swing through the air
                    switch (swingingState) // This is a state machine representing what phase of an arcing swing the player is currently performing
                    {
                        case 0: // swinging forward (The player is swinging forward through the air in an arcing motion)

                            grapplePivotVerticalAngle += (((swingingBaseSpeed * 0.01f) + (((swingingArcSpeed * 0.02f) + ((swingingLeanSpeed * 0.01f) * Mathf.Abs(swingingArcSpeed * 0.005f))) * Mathf.Abs(swingingBaseSpeed * 0.01f))) / grappleDistance);
                            this.transform.position = new Vector3(grapplePivot.x - ((Mathf.Cos(grapplePivotLateralAngle * toDegrees) * grappleDistance) * Mathf.Cos(grapplePivotVerticalAngle * toDegrees)), (grapplePivot.y + 0.12f) - (Mathf.Sin(grapplePivotVerticalAngle * toDegrees) * grappleDistance), grapplePivot.z - ((Mathf.Sin(grapplePivotLateralAngle * toDegrees) * grappleDistance) * Mathf.Cos(grapplePivotVerticalAngle * toDegrees)));

                            if (swingingBaseSpeed < 100f)
                            {
                                swingingBaseSpeed += 2f;
                            }

                            if (swingingBaseSpeed > 100f)
                            {
                                swingingBaseSpeed = 100f;
                            }

                            if ((180f - (swingingDecelerationAngleDistance / grappleDistance)) < 90f)
                            {
                                if (grapplePivotVerticalAngle >= 90f)
                                {
                                    swingingArcSpeed -= 1f;

                                    if (swingingArcSpeed < 0f)
                                    {
                                        swingingArcSpeed = 0f;
                                    }
                                }
                                else
                                {
                                    if ((swingingBaseSpeed == 100f) && (swingingArcSpeed < 200f))
                                    {
                                        swingingArcSpeed += 1f;
                                    }

                                    if (swingingArcSpeed > 200f)
                                    {
                                        swingingArcSpeed = 200f;
                                    }
                                }
                            }
                            else
                            {
                                if (grapplePivotVerticalAngle >= (180f - (swingingDecelerationAngleDistance / grappleDistance)))
                                {
                                    swingingArcSpeed -= 1f;

                                    if (swingingArcSpeed < 0f)
                                    {
                                        swingingArcSpeed = 0f;
                                    }
                                }
                                else
                                {
                                    if ((swingingBaseSpeed == 100f) && (swingingArcSpeed < 200f))
                                    {
                                        swingingArcSpeed += 1f;
                                    }

                                    if (swingingArcSpeed > 200f)
                                    {
                                        swingingArcSpeed = 200f;
                                    }
                                }
                            }

                            if (grapplePivotVerticalAngle >= 180f)
                            {
                                swingingState = 1;
                            }
                            break;
                        case 1: // easing forward (The player is coming to a stop from a forward arcing motion)

                            if (grapplePivotVerticalAngle >= 270f)
                            {
                                grapplePivotVerticalAngle = 270f;
                                this.transform.position = new Vector3(grapplePivot.x - ((Mathf.Cos(grapplePivotLateralAngle * toDegrees) * grappleDistance) * Mathf.Cos(grapplePivotVerticalAngle * toDegrees)), (grapplePivot.y + 0.12f) - (Mathf.Sin(grapplePivotVerticalAngle * toDegrees) * grappleDistance), grapplePivot.z - ((Mathf.Sin(grapplePivotLateralAngle * toDegrees) * grappleDistance) * Mathf.Cos(grapplePivotVerticalAngle * toDegrees)));

                                swingingState = 2;
                                swingingBaseSpeed = 0f;
                                swingingArcSpeed = 0f;
                                swingingLeanSpeed = 0f;
                            }
                            else
                            {
                                float nextIntendedAngle = (((swingingBaseSpeed * 0.01f) + (((swingingArcSpeed * 0.02f) + ((swingingLeanSpeed * 0.01f) * Mathf.Abs(swingingArcSpeed * 0.005f))) * Mathf.Abs(swingingBaseSpeed * 0.01f))) / grappleDistance);
                                grapplePivotVerticalAngle += nextIntendedAngle * (-Mathf.Log((((grapplePivotVerticalAngle + nextIntendedAngle) - 180f) + swingingEndEasingDecelerationDividend) / swingingEndEasingDecelerationDivisor));
                                this.transform.position = new Vector3(grapplePivot.x - ((Mathf.Cos(grapplePivotLateralAngle * toDegrees) * grappleDistance) * Mathf.Cos(grapplePivotVerticalAngle * toDegrees)), (grapplePivot.y + 0.12f) - (Mathf.Sin(grapplePivotVerticalAngle * toDegrees) * grappleDistance), grapplePivot.z - ((Mathf.Sin(grapplePivotLateralAngle * toDegrees) * grappleDistance) * Mathf.Cos(grapplePivotVerticalAngle * toDegrees)));

                                if (swingingBaseSpeed > 0f)
                                {
                                    swingingBaseSpeed -= 1.25f;
                                }

                                if (swingingBaseSpeed < 0f)
                                {
                                    swingingBaseSpeed = 0f;
                                }

                                if (swingingArcSpeed > 0f)
                                {
                                    swingingArcSpeed -= 1f;
                                }

                                if (swingingArcSpeed < 0f)
                                {
                                    swingingArcSpeed = 0f;
                                }

                                if (swingingBaseSpeed == 0f)
                                {
                                    swingingState = 2;
                                    swingingBaseSpeed = 0f;
                                    swingingArcSpeed = 0f;
                                    swingingLeanSpeed = 0f;
                                }
                            }
                            break;
                        case 2: // swinging backward (The player is swinging backward through the air in an arcing motion)

                            grapplePivotVerticalAngle += (((swingingBaseSpeed * 0.01f) + (((swingingArcSpeed * 0.02f) + ((swingingLeanSpeed * 0.01f) * Mathf.Abs(swingingArcSpeed * 0.005f))) * Mathf.Abs(swingingBaseSpeed * 0.01f))) / grappleDistance);
                            this.transform.position = new Vector3(grapplePivot.x - ((Mathf.Cos(grapplePivotLateralAngle * toDegrees) * grappleDistance) * Mathf.Cos(grapplePivotVerticalAngle * toDegrees)), (grapplePivot.y + 0.12f) - (Mathf.Sin(grapplePivotVerticalAngle * toDegrees) * grappleDistance), grapplePivot.z - ((Mathf.Sin(grapplePivotLateralAngle * toDegrees) * grappleDistance) * Mathf.Cos(grapplePivotVerticalAngle * toDegrees)));

                            if (swingingBaseSpeed > -100f)
                            {
                                swingingBaseSpeed -= 2f;
                            }

                            if (swingingBaseSpeed < -100f)
                            {
                                swingingBaseSpeed = -100f;
                            }

                            if ((0f + (swingingDecelerationAngleDistance / grappleDistance)) > 90f)
                            {
                                if (grapplePivotVerticalAngle <= 90f)
                                {
                                    swingingArcSpeed += 1f;

                                    if (swingingArcSpeed > 0f)
                                    {
                                        swingingArcSpeed = 0f;
                                    }
                                }
                                else
                                {
                                    if ((swingingBaseSpeed == -100f) && (swingingArcSpeed > -200f))
                                    {
                                        swingingArcSpeed -= 1f;
                                    }

                                    if (swingingArcSpeed < -200f)
                                    {
                                        swingingArcSpeed = -200f;
                                    }
                                }
                            }
                            else
                            {
                                if (grapplePivotVerticalAngle <= (0f + (swingingDecelerationAngleDistance / grappleDistance)))
                                {
                                    swingingArcSpeed += 1f;

                                    if (swingingArcSpeed > 0f)
                                    {
                                        swingingArcSpeed = 0f;
                                    }
                                }
                                else
                                {
                                    if ((swingingBaseSpeed == -100f) && (swingingArcSpeed > -200f))
                                    {
                                        swingingArcSpeed -= 1f;
                                    }

                                    if (swingingArcSpeed < -200f)
                                    {
                                        swingingArcSpeed = -200f;
                                    }
                                }
                            }

                            if (grapplePivotVerticalAngle <= 0f)
                            {
                                swingingState = 3;
                            }
                            break;
                        case 3: // easing backward (The player is coming to a stop from a backward arcing motion)

                            if (grapplePivotVerticalAngle <= -90f)
                            {
                                grapplePivotVerticalAngle = -90f;
                                this.transform.position = new Vector3(grapplePivot.x - ((Mathf.Cos(grapplePivotLateralAngle * toDegrees) * grappleDistance) * Mathf.Cos(grapplePivotVerticalAngle * toDegrees)), (grapplePivot.y + 0.12f) - (Mathf.Sin(grapplePivotVerticalAngle * toDegrees) * grappleDistance), grapplePivot.z - ((Mathf.Sin(grapplePivotLateralAngle * toDegrees) * grappleDistance) * Mathf.Cos(grapplePivotVerticalAngle * toDegrees)));

                                swingingState = 0;
                                swingingBaseSpeed = 0f;
                                swingingArcSpeed = 0f;
                                swingingLeanSpeed = 0f;
                            }
                            else
                            {
                                float nextIntendedAngle = (((swingingBaseSpeed * 0.01f) + (((swingingArcSpeed * 0.02f) + ((swingingLeanSpeed * 0.01f) * Mathf.Abs(swingingArcSpeed * 0.005f))) * Mathf.Abs(swingingBaseSpeed * 0.01f))) / grappleDistance);
                                grapplePivotVerticalAngle += nextIntendedAngle * (-Mathf.Log(((-(grapplePivotVerticalAngle + nextIntendedAngle)) + swingingEndEasingDecelerationDividend) / swingingEndEasingDecelerationDivisor));
                                this.transform.position = new Vector3(grapplePivot.x - ((Mathf.Cos(grapplePivotLateralAngle * toDegrees) * grappleDistance) * Mathf.Cos(grapplePivotVerticalAngle * toDegrees)), (grapplePivot.y + 0.12f) - (Mathf.Sin(grapplePivotVerticalAngle * toDegrees) * grappleDistance), grapplePivot.z - ((Mathf.Sin(grapplePivotLateralAngle * toDegrees) * grappleDistance) * Mathf.Cos(grapplePivotVerticalAngle * toDegrees)));

                                if (swingingBaseSpeed < 0f)
                                {
                                    swingingBaseSpeed += 1.25f;
                                }

                                if (swingingBaseSpeed > 0f)
                                {
                                    swingingBaseSpeed = 0f;
                                }

                                if (swingingArcSpeed < 0f)
                                {
                                    swingingArcSpeed += 1f;
                                }

                                if (swingingArcSpeed > 0f)
                                {
                                    swingingArcSpeed = 0f;
                                }

                                if (swingingBaseSpeed == 0f)
                                {
                                    swingingState = 0;
                                    swingingBaseSpeed = 0f;
                                    swingingArcSpeed = 0f;
                                    swingingLeanSpeed = 0f;
                                }
                            }
                            break;
                    }
                }

                if (grappleActionInterrupted)
                {
                    grappleSurface.GetComponent<SurfaceLogic>().eventPlayerWebGrappleLineBroke();
                }

                break;
            case 10: // dead (The player has died and no longer has control of their character)

                camera.GetComponent<MouseAimCamera>().locked = true;
                if (!arachnophobiaMode)
                {
                    this.transform.rotation = Quaternion.Euler(0f, facingAngle, this.transform.rotation.eulerAngles.z);
                    spiderAnimationPlayer.cueAnimEndWalking = true;
                    spiderAnimationPlayer.cueAnimDying = true;
                }
                else
                {
                    this.transform.rotation = Quaternion.Euler(this.transform.rotation.eulerAngles.x - 1f, this.transform.rotation.eulerAngles.y, this.transform.rotation.eulerAngles.z);
                    if (this.transform.rotation.eulerAngles.x <= 280f)
                    {
                        this.transform.rotation = Quaternion.Euler(this.transform.rotation.eulerAngles.x + 1f, this.transform.rotation.eulerAngles.y, this.transform.rotation.eulerAngles.z);
                    }
                }

                if (menuWaitTimer > 0)
                {
                    menuWaitTimer--;
                }
                else
                {
                    menuManager.ShowDeathMenu();
                }
                
                break;
            case 11: // won (The player has completed their current level objective)

                camera.GetComponent<MouseAimCamera>().locked = true;
                if (!arachnophobiaMode)
                {
                    camera.GetComponent<MouseAimCamera>().noSpin = false;
                    this.transform.rotation = Quaternion.Euler(this.transform.rotation.eulerAngles.x, facingAngle, this.transform.rotation.eulerAngles.z);
                    spiderAnimationPlayer.cueAnimEndWalking = true;
                    spiderAnimationPlayer.cueAnimJumping = true;
                }
                else
                {
                    camera.GetComponent<MouseAimCamera>().noSpin = true;
                    this.transform.rotation = Quaternion.Euler(this.transform.rotation.eulerAngles.x, this.transform.rotation.eulerAngles.y + 1.2f, this.transform.rotation.eulerAngles.z);
                }

                if (menuWaitTimer > 0)
                {
                    menuWaitTimer--;
                }
                else
                {
                    menuManager.ShowWinMenu();
                }

                break;
        }

        // Check if the player is holding the right mouse button
        if (Input.GetMouseButton(1) && !rightMouseActive)
        {
            rightMouseActive = true;
        }

        // If the player has a web grapple line active then continuously reposition it relative to them
        if (webGrappleActive)
        {
            grappleWebLineStart = new Vector3(this.transform.position.x + (Mathf.Sin((facingAngle + 180) * toDegrees) * 0.43f), this.transform.position.y - 0.12f, this.transform.position.z + (Mathf.Cos((facingAngle + 180) * toDegrees) * 0.43f));
            positionWebGrappleLine(grappleWebLineStart, grappleWebLinePivot1, grappleLine1, (webGrappleRetractTimer / 50f));
        }
    }

    // Transforms a web grapple line between the spider and the current grapple hit point to make it look visually correct
    void positionWebGrappleLine(Vector3 start, Vector3 pivot, GameObject webLine, float extensionPercentage)
    {
        float lineDistance = Vector3.Distance(start, pivot);

        Vector3 pivotOriginOffset = new Vector3(pivot.x - start.x, pivot.y - start.y, pivot.z - start.z);
        float pivotLateralAngle = Mathf.Atan2(pivotOriginOffset.z, pivotOriginOffset.x) * Mathf.Rad2Deg;
        float pivotLateralDistance = Mathf.Sqrt((pivotOriginOffset.x * pivotOriginOffset.x) + (pivotOriginOffset.z * pivotOriginOffset.z));
        float pivotVerticalAngle = Mathf.Atan2(pivotOriginOffset.y, pivotLateralDistance) * Mathf.Rad2Deg;

        webLine.transform.position = new Vector3(start.x + (pivotOriginOffset.x * (0.5f * extensionPercentage)), start.y + (pivotOriginOffset.y * (0.5f * extensionPercentage)), start.z + (pivotOriginOffset.z * (0.5f * extensionPercentage)));
        webLine.transform.rotation = Quaternion.Euler(-pivotVerticalAngle, (90 - pivotLateralAngle), 0);
        webLine.transform.localScale = new Vector3(1, 1, (lineDistance * extensionPercentage));
    }


    int processStandardWallCollisions()
    {
        // Wall raycasts will have a lower ray check and a higher ray check to give a wall more range to affect the player
        int outcome = 0;

        wallSlideForwardSpeed = 0f;
        wallSlideHorizontalSpeed = 0f;

        // Check if the player is near any surrounding walls on the player's four lateral sides relative to their facing angle
        if (!againstWall)
        {
            wallCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y - 0.34f, this.transform.position.z), -this.transform.right);
            surroundingWallCollisionStrikes[0] = Physics.Raycast(wallCheck, out hit, 0.5f);
            surroundingWallCollisionHitWallObjects[0] = hit;

            wallCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y - 0.17f, this.transform.position.z), -this.transform.right);
            surroundingWallCollisionStrikes[1] = Physics.Raycast(wallCheck, out hit, 0.5f);
            surroundingWallCollisionHitWallObjects[1] = hit;

            wallCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y - 0.34f, this.transform.position.z), this.transform.right);
            surroundingWallCollisionStrikes[2] = Physics.Raycast(wallCheck, out hit, 0.5f);
            surroundingWallCollisionHitWallObjects[2] = hit;

            wallCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y - 0.17f, this.transform.position.z), this.transform.right);
            surroundingWallCollisionStrikes[3] = Physics.Raycast(wallCheck, out hit, 0.5f);
            surroundingWallCollisionHitWallObjects[3] = hit;

            wallCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y - 0.34f, this.transform.position.z), -this.transform.forward);
            surroundingWallCollisionStrikes[4] = Physics.Raycast(wallCheck, out hit, 0.5f);
            surroundingWallCollisionHitWallObjects[4] = hit;

            wallCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y - 0.17f, this.transform.position.z), -this.transform.forward);
            surroundingWallCollisionStrikes[5] = Physics.Raycast(wallCheck, out hit, 0.5f);
            surroundingWallCollisionHitWallObjects[5] = hit;

            wallCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y - 0.34f, this.transform.position.z), this.transform.forward);
            surroundingWallCollisionStrikes[6] = Physics.Raycast(wallCheck, out hit, 0.5f);
            surroundingWallCollisionHitWallObjects[6] = hit;

            wallCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y - 0.17f, this.transform.position.z), this.transform.forward);
            surroundingWallCollisionStrikes[7] = Physics.Raycast(wallCheck, out hit, 0.5f);
            surroundingWallCollisionHitWallObjects[7] = hit;

            // If the player touches a surrounding wall set that wall to their targeted wall and position them up against that wall as they enter into it
            for (int i = 0; i < 8; i++)
            {
                switch (surroundingWallCollisionStrikes[i])
                {
                    case true:
                        if (surroundingWallCollisionHitWallObjects[i].collider.TryGetComponent(out Transform t))
                        {
                            if (t.GetComponent<SurfaceLogic>().surfaceType == 1) //wall surface type
                            {
                                float hitPointX = surroundingWallCollisionHitWallObjects[i].point.x;
                                float hitPointZ = surroundingWallCollisionHitWallObjects[i].point.z;
                                againstWall = true;
                                outcome = 1;
                                float wallLateralSlidePercentage = 1f - ((((hitPointX - this.transform.position.x) * (hitPointX - this.transform.position.x)) + ((hitPointZ - this.transform.position.z) * (hitPointZ - this.transform.position.z))) / ((0.5f + flankingSpeed) * (0.5f + flankingSpeed)));

                                float wallLateralSlideStrength = Mathf.Sin(((facingAngle + (90 - strafeAngle)) - t.rotation.eulerAngles.y) * toDegrees);

                                this.transform.position = new Vector3(hitPointX - (0.5f * Mathf.Sin(t.rotation.eulerAngles.y * toDegrees)), this.transform.position.y, hitPointZ - (0.5f * Mathf.Cos(t.rotation.eulerAngles.y * toDegrees)));

                                forwardSpeed = wallLateralSlideStrength * ((wallLateralSlidePercentage * flankingSpeed) * -Mathf.Sin(t.rotation.eulerAngles.y * toDegrees));
                                horizontalSpeed = wallLateralSlideStrength * ((wallLateralSlidePercentage * flankingSpeed) * Mathf.Cos(t.rotation.eulerAngles.y * toDegrees));
                                currentWall = t.gameObject;

                                wallLateralSlideStrength *= flankingSpeed;
                                wallSlideForwardSpeed = wallLateralSlideStrength * -Mathf.Sin(currentWall.transform.rotation.eulerAngles.y * toDegrees);
                                wallSlideHorizontalSpeed = wallLateralSlideStrength * Mathf.Cos(currentWall.transform.rotation.eulerAngles.y * toDegrees);
                            }
                        }
                        i = 8;
                        break;
                }
            }
        }

        // Move the player laterally against the wall they're currently up against
        if (againstWall)
        {
            float wallLateralSlideStrength = flankingSpeed * Mathf.Sin(((facingAngle + (90 - strafeAngle)) - currentWall.transform.rotation.eulerAngles.y) * toDegrees);

            wallSlideForwardSpeed = wallLateralSlideStrength * -Mathf.Sin(currentWall.transform.rotation.eulerAngles.y * toDegrees);
            wallSlideHorizontalSpeed = wallLateralSlideStrength * Mathf.Cos(currentWall.transform.rotation.eulerAngles.y * toDegrees);

            Vector3 wallOutwardRotation = new Vector3(0f, (currentWall.transform.rotation.eulerAngles.y) + 180f, 0f);
            Vector3 wallForwardParallelRotation = new Vector3(0f, Mathf.Repeat(currentWall.transform.rotation.eulerAngles.y, 360) + (90f * Mathf.Sign(wallLateralSlideStrength)), 0f);

            wallCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y - 0.34f, this.transform.position.z), Quaternion.Euler(wallForwardParallelRotation) * Vector3.forward);

            bool hitCornerPerpendicularWall = false;

            // Check to see if the player is entering into a wide corner between walls and translate their position and speed to the opposite wall of the corner
            if (Physics.Raycast(wallCheck, out hit, 0.5f) && (flankingSpeed > 0))
            {
                if (hit.collider.TryGetComponent(out Transform t))
                {
                    float cornerAngle = Mathf.Abs(currentWall.transform.rotation.eulerAngles.y - t.rotation.eulerAngles.y);
                    if (cornerAngle > 180)
                    {
                        cornerAngle %= 180;
                    }
                    else
                    {
                        cornerAngle = 180 - (cornerAngle % 180);
                    }

                    if ((t.GetComponent<SurfaceLogic>().surfaceType == 1) && (cornerAngle > 70))
                    {
                        this.transform.position = new Vector3(hit.point.x - ((Mathf.Sign(wallLateralSlideStrength) * 0.5f) * Mathf.Cos(currentWall.transform.rotation.eulerAngles.y * toDegrees)), this.transform.position.y, hit.point.z - ((Mathf.Sign(wallLateralSlideStrength) * 0.5f) * -Mathf.Sin(currentWall.transform.rotation.eulerAngles.y * toDegrees)));
                        wallLateralSlideStrength = 0f;
                        wallSlideForwardSpeed = 0f;
                        wallSlideHorizontalSpeed = 0f;
                        currentWall = t.gameObject;
                        hitCornerPerpendicularWall = true;
                    }
                }
            }
            else
            {
                wallCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y - 0.17f, this.transform.position.z), Quaternion.Euler(wallForwardParallelRotation) * Vector3.forward);

                if (Physics.Raycast(wallCheck, out hit, 0.5f) && (flankingSpeed > 0))
                {
                    if (hit.collider.TryGetComponent(out Transform t))
                    {
                        float cornerAngle = Mathf.Abs(currentWall.transform.rotation.eulerAngles.y - t.rotation.eulerAngles.y);
                        if (cornerAngle > 180)
                        {
                            cornerAngle %= 180;
                        }
                        else
                        {
                            cornerAngle = 180 - (cornerAngle % 180);
                        }

                        if ((t.GetComponent<SurfaceLogic>().surfaceType == 1) && (cornerAngle > 70))
                        {
                            this.transform.position = new Vector3(hit.point.x - ((Mathf.Sign(wallLateralSlideStrength) * 0.5f) * Mathf.Cos(currentWall.transform.rotation.eulerAngles.y * toDegrees)), this.transform.position.y, hit.point.z - ((Mathf.Sign(wallLateralSlideStrength) * 0.5f) * -Mathf.Sin(currentWall.transform.rotation.eulerAngles.y * toDegrees)));
                            wallLateralSlideStrength = 0f;
                            wallSlideForwardSpeed = 0f;
                            wallSlideHorizontalSpeed = 0f;
                            currentWall = t.gameObject;
                            hitCornerPerpendicularWall = true;
                        }
                    }
                }
            }

            Vector3 wallInwardRotation = new Vector3(0f, currentWall.transform.rotation.eulerAngles.y, 0f);

            // Adjust the player's position away from the initial wall in the wide corner along the opposite corner wall to space them out of the wide corner
            if (hitCornerPerpendicularWall)
            {
                wallCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y - 0.34f, this.transform.position.z), Quaternion.Euler(wallInwardRotation) * Vector3.forward);

                if (Physics.Raycast(wallCheck, out hit, 0.5f) && (flankingSpeed > 0))
                {
                    if (hit.collider.TryGetComponent(out Transform t))
                    {
                        if (t.GetComponent<SurfaceLogic>().surfaceType == 1)
                        {
                            this.transform.position = new Vector3(hit.point.x - (0.5f * Mathf.Sin(currentWall.transform.rotation.eulerAngles.y * toDegrees)), this.transform.position.y, hit.point.z - (0.5f * Mathf.Cos(currentWall.transform.rotation.eulerAngles.y * toDegrees)));
                        }
                    }
                }
                else
                {
                    wallCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y - 0.17f, this.transform.position.z), Quaternion.Euler(wallInwardRotation) * Vector3.forward);

                    if (Physics.Raycast(wallCheck, out hit, 0.5f) && (flankingSpeed > 0))
                    {
                        if (hit.collider.TryGetComponent(out Transform t))
                        {
                            if (t.GetComponent<SurfaceLogic>().surfaceType == 1)
                            {
                                this.transform.position = new Vector3(hit.point.x - (0.5f * Mathf.Sin(currentWall.transform.rotation.eulerAngles.y * toDegrees)), this.transform.position.y, hit.point.z - (0.5f * Mathf.Cos(currentWall.transform.rotation.eulerAngles.y * toDegrees)));
                            }
                        }
                    }
                }
            }


            float enteringCornerFromInside = 1;
            float cornerEnterSideCheckDistance = 0f;

            wallCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y - 0.34f, this.transform.position.z), Quaternion.Euler(wallOutwardRotation) * Vector3.forward);

            // Check to see which side of a tight corner the player is entering into
            // If one of these raycasts hit then the player is entering into the corner from the inside
            // (Inside is where the two walls converge to a point)
            // (Outside is where the two walls diverge away from each other)
            if (Physics.Raycast(wallCheck, out hit, 0.6f) && (flankingSpeed > 0))
            {
                cornerEnterSideCheckDistance = ((this.transform.position.x - hit.point.x) * (this.transform.position.x - hit.point.x)) + ((this.transform.position.z - hit.point.z) * (this.transform.position.z - hit.point.z));
            }
            else
            {
                wallCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y - 0.17f, this.transform.position.z), Quaternion.Euler(wallOutwardRotation) * Vector3.forward);
                if (Physics.Raycast(wallCheck, out hit, 0.6f) && (flankingSpeed > 0))
                {
                    cornerEnterSideCheckDistance = ((this.transform.position.x - hit.point.x) * (this.transform.position.x - hit.point.x)) + ((this.transform.position.z - hit.point.z) * (this.transform.position.z - hit.point.z));
                }
            }

            wallCheck = new Ray(new Vector3(this.transform.position.x + wallSlideHorizontalSpeed, this.transform.position.y - 0.34f, this.transform.position.z + wallSlideForwardSpeed), Quaternion.Euler(wallOutwardRotation) * Vector3.forward);

            // Check to see if the player is entering into a tight corner and if so then push them out of it
            if (Physics.Raycast(wallCheck, out hit, 0.5f) && (flankingSpeed > 0))
            {
                if (hit.collider.TryGetComponent(out Transform t))
                {
                    if ((t.GetComponent<SurfaceLogic>().surfaceType == 1) && (Mathf.Abs((t.rotation.eulerAngles.y % 180) - (currentWall.transform.rotation.eulerAngles.y % 180)) >= 0.001f))
                    {
                        float cornerAngle = Mathf.Abs((currentWall.transform.rotation.eulerAngles.y - (Mathf.Floor(currentWall.transform.rotation.eulerAngles.y / 90f) * 90f)) - (t.rotation.eulerAngles.y - (Mathf.Floor(t.rotation.eulerAngles.y / 90f) * 90f)));
                        if ((Mathf.Abs(Mathf.Floor(currentWall.transform.rotation.eulerAngles.y / 90f) - Mathf.Floor(t.rotation.eulerAngles.y / 90f)) % 2) != 0)
                        {
                            cornerAngle = 90f - cornerAngle;
                        }

                        float cornerEnterDistance = (((this.transform.position.x + wallSlideHorizontalSpeed) - hit.point.x) * ((this.transform.position.x + wallSlideHorizontalSpeed) - hit.point.x)) + (((this.transform.position.z + wallSlideForwardSpeed) - hit.point.z) * ((this.transform.position.z + wallSlideForwardSpeed) - hit.point.z));

                        float wallCornerDistance = Mathf.Sqrt(cornerEnterDistance);

                        float wallLateralSlideStrengthOffsetDivisor = Mathf.Tan(cornerAngle * toDegrees);

                        if (cornerEnterDistance > cornerEnterSideCheckDistance)
                        {
                            enteringCornerFromInside = -1;
                        }

                        wallLateralSlideStrength -= ((enteringCornerFromInside * Mathf.Sign(wallLateralSlideStrength)) * ((0.5f / wallLateralSlideStrengthOffsetDivisor) - (wallCornerDistance / wallLateralSlideStrengthOffsetDivisor)));
                        wallSlideForwardSpeed = wallLateralSlideStrength * -Mathf.Sin(currentWall.transform.rotation.eulerAngles.y * toDegrees);
                        wallSlideHorizontalSpeed = wallLateralSlideStrength * Mathf.Cos(currentWall.transform.rotation.eulerAngles.y * toDegrees);
                    }
                }
            }
            else
            {
                wallCheck = new Ray(new Vector3(this.transform.position.x + wallSlideHorizontalSpeed, this.transform.position.y - 0.17f, this.transform.position.z + wallSlideForwardSpeed), Quaternion.Euler(wallOutwardRotation) * Vector3.forward);

                if (Physics.Raycast(wallCheck, out hit, 0.5f) && (flankingSpeed > 0))
                {
                    if (hit.collider.TryGetComponent(out Transform t))
                    {
                        if ((t.GetComponent<SurfaceLogic>().surfaceType == 1) && (Mathf.Abs((t.rotation.eulerAngles.y % 180) - (currentWall.transform.rotation.eulerAngles.y % 180)) >= 0.001f))
                        {
                            float cornerAngle = Mathf.Abs((currentWall.transform.rotation.eulerAngles.y - (Mathf.Floor(currentWall.transform.rotation.eulerAngles.y / 90f) * 90f)) - (t.rotation.eulerAngles.y - (Mathf.Floor(t.rotation.eulerAngles.y / 90f) * 90f)));
                            if ((Mathf.Abs(Mathf.Floor(currentWall.transform.rotation.eulerAngles.y / 90f) - Mathf.Floor(t.rotation.eulerAngles.y / 90f)) % 2) != 0)
                            {
                                cornerAngle = 90f - cornerAngle;
                            }

                            float cornerEnterDistance = (((this.transform.position.x + wallSlideHorizontalSpeed) - hit.point.x) * ((this.transform.position.x + wallSlideHorizontalSpeed) - hit.point.x)) + (((this.transform.position.z + wallSlideForwardSpeed) - hit.point.z) * ((this.transform.position.z + wallSlideForwardSpeed) - hit.point.z));

                            float wallCornerDistance = Mathf.Sqrt(cornerEnterDistance);

                            float wallLateralSlideStrengthOffsetDivisor = Mathf.Tan(cornerAngle * toDegrees);

                            if (cornerEnterDistance > cornerEnterSideCheckDistance)
                            {
                                enteringCornerFromInside = -1;
                            }

                            wallLateralSlideStrength -= ((enteringCornerFromInside * Mathf.Sign(wallLateralSlideStrength)) * ((0.5f / wallLateralSlideStrengthOffsetDivisor) - (wallCornerDistance / wallLateralSlideStrengthOffsetDivisor)));
                            wallSlideForwardSpeed = wallLateralSlideStrength * -Mathf.Sin(currentWall.transform.rotation.eulerAngles.y * toDegrees);
                            wallSlideHorizontalSpeed = wallLateralSlideStrength * Mathf.Cos(currentWall.transform.rotation.eulerAngles.y * toDegrees);
                        }
                    }
                }
            }

            int currentWallCollideMisses = 0;
            wallCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y - 0.34f, this.transform.position.z), Quaternion.Euler(wallInwardRotation) * Vector3.forward);

            // Check to see if the player is no longer touching their current wall or if they're touching a different wall
            // If the player is touching a different wall then translate their position to up against the other wall
            if (Physics.Raycast(wallCheck, out hit, 0.501f))
            {
                if (hit.collider.TryGetComponent(out Transform t))
                {
                    if (t.GetComponent<SurfaceLogic>().surfaceType == 1) //wall surface type
                    {
                        if (t.gameObject != currentWall)
                        {
                            currentWall = t.gameObject;
                            wallInwardRotation = new Vector3(0f, currentWall.transform.rotation.eulerAngles.y, 0f);
                            wallCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y - 0.34f, this.transform.position.z), Quaternion.Euler(wallInwardRotation) * Vector3.forward);

                            if (Physics.Raycast(wallCheck, out hit, 0.501f))
                            {
                                if (hit.collider.TryGetComponent(out Transform t2))
                                {
                                    if ((t2.GetComponent<SurfaceLogic>().surfaceType == 1) && (t.gameObject == t2.gameObject))
                                    {
                                        this.transform.position = new Vector3(hit.point.x - (0.5f * Mathf.Sin(currentWall.transform.rotation.eulerAngles.y * toDegrees)), this.transform.position.y, hit.point.z - (0.5f * Mathf.Cos(currentWall.transform.rotation.eulerAngles.y * toDegrees)));
                                    }
                                }
                            }
                            else
                            {
                                wallCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y - 0.17f, this.transform.position.z), Quaternion.Euler(wallInwardRotation) * Vector3.forward);

                                if (Physics.Raycast(wallCheck, out hit, 0.501f))
                                {
                                    if (hit.collider.TryGetComponent(out Transform t2))
                                    {
                                        if ((t2.GetComponent<SurfaceLogic>().surfaceType == 1) && (t.gameObject == t2.gameObject))
                                        {
                                            this.transform.position = new Vector3(hit.point.x - (0.5f * Mathf.Sin(currentWall.transform.rotation.eulerAngles.y * toDegrees)), this.transform.position.y, hit.point.z - (0.5f * Mathf.Cos(currentWall.transform.rotation.eulerAngles.y * toDegrees)));
                                        }
                                    }
                                }
                            }
                        }
                    }
                    else
                    {
                        currentWallCollideMisses++;
                    }
                }
            }
            else
            {
                currentWallCollideMisses++;
            }

            wallCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y - 0.17f, this.transform.position.z), Quaternion.Euler(wallInwardRotation) * Vector3.forward);

            // Check to see if the player is no longer touching their current wall or if they're touching a different wall
            // If the player is touching a different wall then translate their position to up against the other wall
            if (Physics.Raycast(wallCheck, out hit, 0.501f) && (currentWallCollideMisses == 0))
            {
                if (hit.collider.TryGetComponent(out Transform t))
                {
                    if (t.GetComponent<SurfaceLogic>().surfaceType == 1) //wall surface type
                    {
                        if (t.gameObject != currentWall)
                        {
                            currentWall = t.gameObject;
                            wallInwardRotation = new Vector3(0f, currentWall.transform.rotation.eulerAngles.y, 0f);
                            wallCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y - 0.34f, this.transform.position.z), Quaternion.Euler(wallInwardRotation) * Vector3.forward);

                            if (Physics.Raycast(wallCheck, out hit, 0.501f))
                            {
                                if (hit.collider.TryGetComponent(out Transform t2))
                                {
                                    if ((t2.GetComponent<SurfaceLogic>().surfaceType == 1) && (t.gameObject == t2.gameObject))
                                    {
                                        this.transform.position = new Vector3(hit.point.x - (0.5f * Mathf.Sin(currentWall.transform.rotation.eulerAngles.y * toDegrees)), this.transform.position.y, hit.point.z - (0.5f * Mathf.Cos(currentWall.transform.rotation.eulerAngles.y * toDegrees)));
                                    }
                                }
                            }
                            else
                            {
                                wallCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y - 0.17f, this.transform.position.z), Quaternion.Euler(wallInwardRotation) * Vector3.forward);

                                if (Physics.Raycast(wallCheck, out hit, 0.501f))
                                {
                                    if (hit.collider.TryGetComponent(out Transform t2))
                                    {
                                        if ((t2.GetComponent<SurfaceLogic>().surfaceType == 1) && (t.gameObject == t2.gameObject))
                                        {
                                            this.transform.position = new Vector3(hit.point.x - (0.5f * Mathf.Sin(currentWall.transform.rotation.eulerAngles.y * toDegrees)), this.transform.position.y, hit.point.z - (0.5f * Mathf.Cos(currentWall.transform.rotation.eulerAngles.y * toDegrees)));
                                        }
                                    }
                                }
                            }
                        }
                    }
                    else
                    {
                        currentWallCollideMisses++;
                    }
                }
            }
            else
            {
                currentWallCollideMisses++;
            }

            // If the player is not touching their current wall but is still close by check how far away they are from its edges
            // Give the player a bit more wall collision space before they can break free
            if (currentWallCollideMisses == 2)
            {
                Vector3 wallFloatPoint = this.transform.position;

                Vector2 wallEdge = new Vector2((currentWall.transform.lossyScale.x * 0.5f), (currentWall.transform.lossyScale.y * 0.5f));

                wallFloatPoint = new Vector3(this.transform.position.x + ((0.5f * Mathf.Cos((currentWall.transform.rotation.eulerAngles.y - 90) * toDegrees)) * Mathf.Cos(currentWall.transform.rotation.eulerAngles.x * toDegrees)), this.transform.position.y + (0.5f * -Mathf.Sin(currentWall.transform.rotation.eulerAngles.x * toDegrees)), this.transform.position.z + ((0.5f * -Mathf.Sin((currentWall.transform.rotation.eulerAngles.y - 90) * toDegrees)) * Mathf.Cos(currentWall.transform.rotation.eulerAngles.x * toDegrees)));

                float magnitude = Vector3.Distance(wallFloatPoint, currentWall.transform.position);

                float cylindricalMagnitude = Vector2.Distance(new Vector2(wallFloatPoint.x, wallFloatPoint.z), new Vector2(currentWall.transform.position.x, currentWall.transform.position.z));

                wallFloatPoint = new Vector3(wallFloatPoint.x - currentWall.transform.position.x, wallFloatPoint.y - currentWall.transform.position.y, wallFloatPoint.z - currentWall.transform.position.z);

                float newAngle = (Mathf.Atan2(wallFloatPoint.z, wallFloatPoint.x) * Mathf.Rad2Deg) + currentWall.transform.rotation.eulerAngles.y;

                wallFloatPoint = new Vector3(Mathf.Cos(newAngle * toDegrees) * cylindricalMagnitude, wallFloatPoint.y, Mathf.Sin(newAngle * toDegrees) * cylindricalMagnitude);

                newAngle = (Mathf.Atan2(wallFloatPoint.y, wallFloatPoint.z) * Mathf.Rad2Deg) + (90 - currentWall.transform.rotation.eulerAngles.x);

                if (wallFloatPoint.x >= 0)
                {
                    newAngle = newAngle + 180;
                }

                if (wallFloatPoint.y >= 0)
                {
                    wallFloatPoint = new Vector3(wallFloatPoint.x, 0f, (wallFloatPoint.z - (wallFloatPoint.y * Mathf.Cos(newAngle * toDegrees))));
                }
                else
                {
                    wallFloatPoint = new Vector3(wallFloatPoint.x, 0f, (wallFloatPoint.z + (wallFloatPoint.y * Mathf.Cos(newAngle * toDegrees))));
                }

                if (wallFloatPoint.x > 0)
                {
                    wallFloatPoint = new Vector3(wallFloatPoint.x, wallFloatPoint.y, wallFloatPoint.z - wallFloatPoint.z - wallFloatPoint.z);

                    newAngle = (Mathf.Atan2(wallFloatPoint.z, wallFloatPoint.x) * Mathf.Rad2Deg) - currentWall.transform.rotation.eulerAngles.z;

                    wallFloatPoint = new Vector3(Mathf.Abs(Mathf.Cos(newAngle * toDegrees) * magnitude), wallFloatPoint.y, Mathf.Abs((Mathf.Sin(newAngle * toDegrees) * magnitude) - 0.25f));

                    if (!((wallFloatPoint.x - wallEdge.x) <= 0.5f && (wallFloatPoint.z - wallEdge.y) <= 0.2f))
                    {
                        againstWall = false;
                        wallSlideForwardSpeed = forwardSpeed;
                        wallSlideHorizontalSpeed = horizontalSpeed;
                    }
                }
                else
                {
                    newAngle = (Mathf.Atan2(wallFloatPoint.z, wallFloatPoint.x) * Mathf.Rad2Deg) - currentWall.transform.rotation.eulerAngles.z;

                    wallFloatPoint = new Vector3(Mathf.Abs(Mathf.Cos(newAngle * toDegrees) * magnitude), wallFloatPoint.y, Mathf.Abs((Mathf.Sin(newAngle * toDegrees) * magnitude) - 0.25f));

                    if (!((wallFloatPoint.x - wallEdge.x) <= 0.5f && (wallFloatPoint.z - wallEdge.y) <= 0.2f))
                    {
                        againstWall = false;
                        wallSlideForwardSpeed = forwardSpeed;
                        wallSlideHorizontalSpeed = horizontalSpeed;
                    }
                }
            }

            // If the player's movement angle is not facing towards their current wall then let them break free from it
            if ((Mathf.Repeat(facingAngle + (90f - strafeAngle) + (90f - Mathf.Repeat(currentWall.transform.rotation.eulerAngles.y, 360)), 360) > 180f) && (flankingSpeed > 0))
            {
                againstWall = false;
            }
        }

        wallCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y - 0.34f, this.transform.position.z), Quaternion.Euler(walkingDirection) * Vector3.forward);

        // Check to see if the player is moving into a wall and if so then translate their speed and position to enter them into it
        if (!againstWall)
        {
            if (Physics.Raycast(wallCheck, out hit, 0.5f))
            {
                if (hit.collider.TryGetComponent(out Transform t))
                {
                    if (t.GetComponent<SurfaceLogic>().surfaceType == 1) //wall surface type
                    {
                        againstWall = true;
                        outcome = 1;
                        float wallLateralSlidePercentage = 1f - ((((hit.point.x - this.transform.position.x) * (hit.point.x - this.transform.position.x)) + ((hit.point.z - this.transform.position.z) * (hit.point.z - this.transform.position.z))) / ((0.5f + flankingSpeed) * (0.5f + flankingSpeed)));

                        float wallLateralSlideStrength = Mathf.Sin(((facingAngle + (90 - strafeAngle)) - t.rotation.eulerAngles.y) * toDegrees);

                        float wallHitPointRepositionOffsetX = hit.point.x + ((1f - wallLateralSlidePercentage) * (wallLateralSlideStrength * -Mathf.Cos(t.rotation.eulerAngles.y * toDegrees)));
                        float wallHitPointRepositionOffsetZ = hit.point.z + ((1f - wallLateralSlidePercentage) * (wallLateralSlideStrength * Mathf.Sin(t.rotation.eulerAngles.y * toDegrees)));

                        this.transform.position = new Vector3(wallHitPointRepositionOffsetX - (0.5f * Mathf.Sin(t.rotation.eulerAngles.y * toDegrees)), this.transform.position.y, wallHitPointRepositionOffsetZ - (0.5f * Mathf.Cos(t.rotation.eulerAngles.y * toDegrees)));

                        forwardSpeed = wallLateralSlideStrength * ((wallLateralSlidePercentage * flankingSpeed) * -Mathf.Sin(t.rotation.eulerAngles.y * toDegrees));
                        horizontalSpeed = wallLateralSlideStrength * ((wallLateralSlidePercentage * flankingSpeed) * Mathf.Cos(t.rotation.eulerAngles.y * toDegrees));
                        currentWall = t.gameObject;

                        wallLateralSlideStrength *= flankingSpeed;
                        wallSlideForwardSpeed = wallLateralSlideStrength * -Mathf.Sin(currentWall.transform.rotation.eulerAngles.y * toDegrees);
                        wallSlideHorizontalSpeed = wallLateralSlideStrength * Mathf.Cos(currentWall.transform.rotation.eulerAngles.y * toDegrees);

                    }
                }
            }
            else
            {
                wallCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y - 0.17f, this.transform.position.z), Quaternion.Euler(walkingDirection) * Vector3.forward);
                if (Physics.Raycast(wallCheck, out hit, 0.5f))
                {
                    if (hit.collider.TryGetComponent(out Transform t))
                    {
                        if (t.GetComponent<SurfaceLogic>().surfaceType == 1) //wall surface type
                        {
                            againstWall = true;
                            outcome = 1;
                            float wallLateralSlidePercentage = 1f - ((((hit.point.x - this.transform.position.x) * (hit.point.x - this.transform.position.x)) + ((hit.point.z - this.transform.position.z) * (hit.point.z - this.transform.position.z))) / ((0.5f + flankingSpeed) * (0.5f + flankingSpeed)));

                            float wallLateralSlideStrength = Mathf.Sin(((facingAngle + (90 - strafeAngle)) - t.rotation.eulerAngles.y) * toDegrees);

                            float wallHitPointRepositionOffsetX = hit.point.x + ((1f - wallLateralSlidePercentage) * (wallLateralSlideStrength * -Mathf.Cos(t.rotation.eulerAngles.y * toDegrees)));
                            float wallHitPointRepositionOffsetZ = hit.point.z + ((1f - wallLateralSlidePercentage) * (wallLateralSlideStrength * Mathf.Sin(t.rotation.eulerAngles.y * toDegrees)));

                            this.transform.position = new Vector3(wallHitPointRepositionOffsetX - (0.5f * Mathf.Sin(t.rotation.eulerAngles.y * toDegrees)), this.transform.position.y, wallHitPointRepositionOffsetZ - (0.5f * Mathf.Cos(t.rotation.eulerAngles.y * toDegrees)));

                            forwardSpeed = wallLateralSlideStrength * ((wallLateralSlidePercentage * flankingSpeed) * -Mathf.Sin(t.rotation.eulerAngles.y * toDegrees));
                            horizontalSpeed = wallLateralSlideStrength * ((wallLateralSlidePercentage * flankingSpeed) * Mathf.Cos(t.rotation.eulerAngles.y * toDegrees));
                            currentWall = t.gameObject;

                            wallLateralSlideStrength *= flankingSpeed;
                            wallSlideForwardSpeed = wallLateralSlideStrength * -Mathf.Sin(currentWall.transform.rotation.eulerAngles.y * toDegrees);
                            wallSlideHorizontalSpeed = wallLateralSlideStrength * Mathf.Cos(currentWall.transform.rotation.eulerAngles.y * toDegrees);
                        }
                    }
                }
            }
        }


        // Translate the player's lateral wall movement speed to their forward and horizontal movement speeds (both alligned perpendicularly to the wall's facing angle)
        if (againstWall)
        {
            forwardSpeed = wallSlideForwardSpeed;
            horizontalSpeed = wallSlideHorizontalSpeed;
        }

        return outcome;
    }
}
