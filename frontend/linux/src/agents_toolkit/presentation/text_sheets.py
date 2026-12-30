"""The texts of the sheets over the settings window (docs/settings-sheets/PLAN.md; the Windows client's
Resources/Texts.Sheets.cs and the sheets' texts of Texts.Configurations.cs, Texts.Versions.cs, Texts.Machines.cs,
Texts.Folders.cs and Texts.Memory.cs)."""

from __future__ import annotations

from agents_toolkit.presentation.text_base import Text, TextsBase


class SheetTexts(TextsBase):
    __slots__ = ()

    # Steps and the frame.
    sheet_step_choose = Text("SheetStepChoose")
    sheet_step_review = Text("SheetStepReview")
    sheet_step_done = Text("SheetStepDone")
    sheet_step_target = Text("SheetStepTarget")
    sheet_reading = Text("SheetReading")
    sheet_working = Text("SheetWorking")

    # Subscriptions.
    subscription_sheet_title = Text("SubscriptionSheetTitle")
    edit_subscription = Text("EditSubscription")

    # Configurations.
    new_configuration_title = Text("NewConfigurationTitle")
    edit_configuration_title = Text("EditConfigurationTitle")
    edit_configuration = Text("EditConfiguration")
    config_step_start = Text("ConfigStepStart")
    config_step_name = Text("ConfigStepName")
    config_step_flags = Text("ConfigStepFlags")
    config_step_variables = Text("ConfigStepVariables")
    config_step_check = Text("ConfigStepCheck")
    config_start_field = Text("ConfigStartField")
    config_add = Text("ConfigAdd")
    config_done = Text("ConfigDone")

    # Installations.
    switch_version_button = Text("SwitchVersionButton")
    install_sheet_title = Text("InstallSheetTitle")
    switch_sheet_title = Text("SwitchSheetTitle")
    versions_step_method = Text("VersionsStepMethod")
    versions_step_install = Text("VersionsStepInstall")
    versions_step_version = Text("VersionsStepVersion")
    versions_step_switch = Text("VersionsStepSwitch")
    versions_step_check = Text("VersionsStepCheck")
    versions_step_uninstall = Text("VersionsStepUninstall")
    versions_install_run = Text("VersionsInstallRun")
    versions_switch_run = Text("VersionsSwitchRun")
    versions_wait_install = Text("VersionsWaitInstall")
    versions_wait_switch = Text("VersionsWaitSwitch")
    versions_wait_uninstall = Text("VersionsWaitUninstall")
    versions_installed = Text("VersionsInstalled")
    versions_switched = Text("VersionsSwitched")
    versions_uninstalled = Text("VersionsUninstalled")

    # Machines and folders.
    update_machine_open = Text("UpdateMachineOpen")
    update_sheet_title = Text("UpdateSheetTitle")
    update_sheet_help = Text("UpdateSheetHelp")
    ignores_count = Text("IgnoresCount")
    open_ignores = Text("OpenIgnores")
    patterns_sheet_title = Text("PatternsSheetTitle")

    # Memory.
    memory_import_step_find = Text("MemoryImportStepFind")
    memory_import_step_choose = Text("MemoryImportStepChoose")
    memory_import_step_import = Text("MemoryImportStepImport")
