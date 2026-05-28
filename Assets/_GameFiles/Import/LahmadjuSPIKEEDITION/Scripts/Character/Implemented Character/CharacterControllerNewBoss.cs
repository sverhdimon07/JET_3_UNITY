using UnityEngine;

public class CharacterControllerNewBoss : CharacterControllerNew, IAllRangesAttacker
{
    private int _counterNew;

    private void Update() //возможно здесь будем корректировать то, куда смотрит ГГ (но возможно это стоит делать не здесь)
    {
        _model.MechanicStateMachine.State.DoWithinFrame(_model);

        if (_counterNew > 0)
        {
            _counterNew += 1;

            if (_counterNew > 50000)
            {
                _counterNew = 0;
            }

            _gameObjectPivot.LookAt(_playerPoint);

            if (Vector3.Distance(transform.position, _playerPoint.position) > 1.1f)
            {
                //_gameObjectPivot.LookAt(new Vector3(_playerPoint.position.x, 0f, _playerPoint.position.y));

                _isCloseToPlayer = false;
                Locomote(new Vector2(transform.forward.x, transform.forward.z));
                counter = 0;
                return;
            }
            _isCloseToPlayer = true;
            Idle();

            if (counter == 0)
            {
                AttackCloseRange(_gameObjectPivot.position, new Vector2(_gameObjectPivot.forward.x, _gameObjectPivot.forward.z));
                counter += 1;
            }
        }
        else if (_counterNew == 0)
        {
            _counterNew += 1;

            if (Vector3.Distance(transform.position, _playerPoint.position) < 3f) //МГ
            {
                _renderAndSkeletonPivot.LookAt(_playerPoint);

                _isCloseToPlayer = false;

                Locomote(/*ThirdPersonCameraControllerPivot, */new Vector2(_lookAndLocomotionPoint.forward.x, _lookAndLocomotionPoint.forward.z));

                counter = 0;

                return;
            }
            _renderAndSkeletonPivot.LookAt(_playerPoint.position);

            _isCloseToPlayer = true;

            Idle();

            if (counter == 0)
            {
                AttackLongRange(_gameObjectPivot.position, new Vector2(_gameObjectPivot.forward.x, _gameObjectPivot.forward.z));

                counter += 1;
            }
        }
    }

    public void AttackCloseRange(Vector3 gameObjectPosition, Vector2 gameObjectRotation)
    {
        _model.AttackCloseRange(gameObjectPosition, gameObjectRotation);
        WaterEffects.Play();
        WaterSound.Play();
    }

    public void AttackLongRange(Vector3 gameObjectPosition, Vector2 gameObjectRotation)
    {
        _model.AttackLongRange(gameObjectPosition, gameObjectRotation);
        LightningEffects.Play();
        LightningSound.Play();
    }
}
