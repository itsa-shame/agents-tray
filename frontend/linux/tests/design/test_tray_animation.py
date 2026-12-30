from __future__ import annotations

import pytest

from agents_toolkit.design import robot_mark, tray_animation
from agents_toolkit.design.rgba import Rgba
from agents_toolkit.design.robot_face import RobotFace
from agents_toolkit.design.tray_icon_state import TrayIconState

ACCENT = Rgba(0x00, 0x5F, 0xB8)


def _facts(sessions: int = 3, working: int = 0, waiting: int = 0, finished: int = 0) -> TrayIconState:
    return TrayIconState(32, sessions, working, False, ACCENT, waiting=waiting, finished=finished)


def _frames(facts: TrayIconState, count: int = 40) -> list[TrayIconState]:
    return [tray_animation.at(facts, tick) for tick in range(count)]


def test_without_sessions_the_icon_is_the_mark_and_idle_ones_make_a_neutral_face() -> None:
    assert tray_animation.still(_facts(0)).face is RobotFace.MARK
    assert tray_animation.still(_facts()).face is RobotFace.NEUTRAL
    assert tray_animation.still(_facts()).lamp == 0
    assert not tray_animation.moves(_facts(0))
    assert not tray_animation.moves(_facts())
    assert len(set(_frames(_facts()))) == 1


def test_a_working_agent_rolls_its_eyes_and_rests_between_the_rolls() -> None:
    frames = _frames(_facts(working=1))
    faces = [frame.face for frame in frames]

    assert tray_animation.moves(_facts(working=1))
    assert list(dict.fromkeys(faces)) == [
        RobotFace.EYES_DOWN,
        RobotFace.EYES_LEFT,
        RobotFace.EYES_UP_LEFT,
        RobotFace.EYES_UP,
        RobotFace.EYES_UP_RIGHT,
        RobotFace.EYES_RIGHT,
    ]
    assert faces.count(RobotFace.EYES_DOWN) > len(faces) / 3
    assert all(frame.lamp == 0 for frame in frames)


@pytest.mark.parametrize("facts", [_facts(waiting=1), _facts(working=1, waiting=1, finished=1)])
def test_a_waiting_agent_is_surprised_under_a_pulsing_lamp_also_while_another_works(facts: TrayIconState) -> None:
    frames = _frames(facts)

    assert tray_animation.moves(facts)
    assert all(frame.face is RobotFace.SURPRISED for frame in frames)
    assert len({frame.lamp for frame in frames}) > 2
    assert all(0.16 <= frame.lamp <= 0.22 for frame in frames)


def test_a_finished_turn_lights_a_steady_lamp() -> None:
    assert not tray_animation.moves(_facts(finished=1))
    assert tray_animation.still(_facts(finished=1)).face is RobotFace.NEUTRAL
    assert tray_animation.still(_facts(finished=1)).lamp > 0
    assert len({frame.lamp for frame in _frames(_facts(working=1, finished=1))}) == 1


def test_without_motion_each_state_still_has_a_look_of_its_own() -> None:
    states = [_facts(0), _facts(), _facts(working=1), _facts(waiting=1), _facts(finished=1)]
    looks = [(still.face, still.lamp > 0) for still in map(tray_animation.still, states)]

    assert len(set(looks)) == len(looks)


def test_each_face_cuts_its_own_eyes_out_of_the_head() -> None:
    assert not robot_mark.contains(5, 10.5, RobotFace.NEUTRAL)  # a flat eye
    assert robot_mark.contains(5, 12, RobotFace.NEUTRAL)
    assert robot_mark.contains(5, 11, RobotFace.SURPRISED)  # a small pupil
    assert not robot_mark.contains(5, 12.6, RobotFace.SURPRISED)  # in a wide eye
    assert not robot_mark.contains(8, 13.6, RobotFace.SURPRISED)  # over an open mouth
    assert robot_mark.contains(5, 12, RobotFace.EYES_DOWN)
    assert not robot_mark.contains(5, 10, RobotFace.EYES_DOWN)
    assert robot_mark.contains(5, 10.4, RobotFace.EYES_UP)
    assert robot_mark.contains(4, 12, RobotFace.EYES_LEFT)
    assert robot_mark.contains(12, 12, RobotFace.EYES_RIGHT)
    assert robot_mark.contains(2.8, 2.4, RobotFace.EYES_UP)  # the antennas stay
