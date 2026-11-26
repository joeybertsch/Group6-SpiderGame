using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SpiderLogic : MonoBehaviour
{
    const float toDegrees = (Mathf.PI / 180f);


    public float facingAngle;
    public float strafeAngle;

    Vector3 walkingDirection;

    float gravity;
    float downwardVelocity;
    int playState;

    bool againstWall;
    GameObject currentWall;

    Ray groundCheck;
    Ray wallCheck;
    Ray ceilingCheck;
    
    RaycastHit hit;

    float movingSpeed;
    float strafingSpeed;
    float flankingSpeed;
    float turningSpeed;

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
        gravity = 0.001f;
        downwardVelocity = 0f;
        playState = 2;
        againstWall = false;
        currentWall = null;
        movingSpeed = 0f;
        strafingSpeed = 0f;
        flankingSpeed = 0f;
        turningSpeed = 0f;
        forwardSpeed = 0f;
        horizontalSpeed = 0f;
        wallSlideForwardSpeed = 0f;
        wallSlideHorizontalSpeed = 0f;
        facingAngle = 0f;
        strafeAngle = 0f;
        walkingDirection = new Vector3(0, 0, 0);
        prevSurface = null;
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        float speedOffset;
        float strafingOffset;


        speedOffset = 0f;
        strafingOffset = 0f;
        forwardSpeed = 0f;
        horizontalSpeed = 0f;


        // Check for player movement inputs
        if (Input.GetKey(KeyCode.W))
        {
            speedOffset += 0.0025f;
        }
        if (Input.GetKey(KeyCode.S))
        {
            speedOffset -= 0.0025f;
        }

        if (Input.GetKey(KeyCode.A))
        {
            strafingOffset -= 0.0025f;
        }
        if (Input.GetKey(KeyCode.D))
        {
            strafingOffset += 0.0025f;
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
        this.transform.rotation = Quaternion.Euler(this.transform.rotation.eulerAngles.x, facingAngle, this.transform.rotation.eulerAngles.z);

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

        switch (playState) // This is a state machine representing what action the player is currently performing
        {
            case 0: // grounded (The player is walking on the ground)

                // Check for any close by walls
                processStandardWallCollisions();
                

                groundCheck = new Ray(new Vector3(this.transform.position.x, this.transform.position.y, this.transform.position.z), -transform.up);
                bool leftFloor = false;
                bool stepBack = false;
                nextIntendedPosition = new Vector3(this.transform.position.x, this.transform.position.y, this.transform.position.z);
                float test = this.transform.position.z;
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
                }
                break;
            case 1: // ascending (The player is rising in the air from a jump)
                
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
        }
        
    }


    void processStandardWallCollisions()
    {
        // Wall raycasts will have a lower ray check and a higher ray check to give a wall more range to affect the player
        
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
    }
}
