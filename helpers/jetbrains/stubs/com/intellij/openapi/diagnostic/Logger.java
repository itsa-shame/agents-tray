package com.intellij.openapi.diagnostic;

/** Compile-only stub of the platform's abstract class (the IDE has the real one). */
public abstract class Logger {
    public static Logger getInstance(Class<?> type) {
        throw new UnsupportedOperationException("stub");
    }

    public void info(String message) {
        throw new UnsupportedOperationException("stub");
    }

    public void warn(String message) {
        throw new UnsupportedOperationException("stub");
    }

    public abstract void warn(String message, Throwable error);
}
