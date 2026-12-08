package com.intellij.openapi.application;

import com.intellij.openapi.util.BuildNumber;

/** Compile-only stub of the platform's abstract class (the IDE has the real one). */
public abstract class ApplicationInfo {
    public static ApplicationInfo getInstance() {
        throw new UnsupportedOperationException("stub");
    }

    public abstract BuildNumber getBuild();
}
