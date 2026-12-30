"""Where a finished session of a server ran, as Recent and the history show it (the Windows client's
Components/Card/Helpers/RecentPlaces.cs): the server's name and the local folder its copy is of. A session resumes
through that local folder, as a new agent starts there; its server path alone is not a folder on this computer."""

from __future__ import annotations

from dataclasses import dataclass

from agents_toolkit.protocol.models import FolderState, Machine, RecentSession, is_local_machine


@dataclass(frozen=True, slots=True)
class RecentPlaces:
    folders: tuple[FolderState, ...] = ()
    machines: tuple[Machine, ...] = ()

    def mapping_of(self, session: RecentSession) -> FolderState | None:
        """The mapping whose server copy is the session's folder; None for this computer's sessions or none left."""
        if is_local_machine(session.machine_id):
            return None
        return next(
            (
                folder
                for folder in self.folders
                if folder.machine_id == session.machine_id and folder.server_folder == session.cwd
            ),
            None,
        )

    def machine_name(self, machine_id: str | None) -> str:
        """The server's name; "" for this computer, the id while the machine is not known yet."""
        if machine_id is None or is_local_machine(machine_id):
            return ""
        return next((machine.name for machine in self.machines if machine.id == machine_id), machine_id)


NONE = RecentPlaces()
