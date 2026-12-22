package com.example.shopqxu000ab.items;

import org.springframework.http.HttpStatus;

public class ItemException extends RuntimeException {

    private static final long serialVersionUID = 1L;

    private final HttpStatus status;

    public ItemException(HttpStatus status, String message) {
        super(message);
        this.status = status;
    }

    public HttpStatus status() {
        return status;
    }
}
