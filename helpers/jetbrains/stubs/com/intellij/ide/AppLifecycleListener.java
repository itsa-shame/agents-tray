package com.intellij.ide;

import java.util.List;

/** Compile-only stub of the platform's interface (the IDE has the real one): the methods the plugin overrides. */
public interface AppLifecycleListener {
    default void appFrameCreated(List<String> commandLineArgs) {
    }

    default void appWillBeClosed(boolean isRestart) {
    }
}
