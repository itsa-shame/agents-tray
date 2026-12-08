package com.intellij.openapi.project;

/** Compile-only stub of the platform's interface (the IDE has the real one). */
public interface Project {
    String getName();

    String getBasePath();

    boolean isDisposed();
}
