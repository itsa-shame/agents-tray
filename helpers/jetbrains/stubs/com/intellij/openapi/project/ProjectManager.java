package com.intellij.openapi.project;

/** Compile-only stub of the platform's abstract class (the IDE has the real one). */
public abstract class ProjectManager {
    public static ProjectManager getInstance() {
        throw new UnsupportedOperationException("stub");
    }

    public abstract Project[] getOpenProjects();
}
