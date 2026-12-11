# Quality Report
Use this file to outline the test strategy for this package.

## Version tested: 1.0.0

## QA Owner: jackpr

## Test strategy
This package takes a the tracked pose driver component and puts it into a package.  This feature has a long history of stability, but must be package-ified to play nicely with the xrsdk refactor.

This package includes basic coverage automated tests.

The Tracked Pose Driver functionality has a lot of radiant manual testing in the input test project because it is such a basic feature. https://github.com/Unity-Technologies/XRInputTests

## Package Status
Manually tested with a few different XR platforms: all pass.

All automated tests pass
