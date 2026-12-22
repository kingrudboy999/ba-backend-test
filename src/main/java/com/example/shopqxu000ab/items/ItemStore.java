package com.example.shopqxu000ab.items;

import java.util.ArrayList;
import java.util.List;
import org.springframework.http.HttpStatus;
import org.springframework.stereotype.Service;

/**
 * The example resource. The items are kept in memory, so they reset when the server restarts: replace this class
 * with a database (for example PostgreSQL with Spring Data JPA and DATABASE_URL) for real data.
 */
@Service
public class ItemStore {

    private final List<Item> items = new ArrayList<>();
    private long nextId = 1;

    public synchronized List<Item> list() {
        return List.copyOf(items);
    }

    public synchronized Item create(String name) {
        String trimmed = name == null ? "" : name.strip();
        if (trimmed.isEmpty()) {
            throw new ItemException(HttpStatus.BAD_REQUEST, "name is required");
        }
        if (trimmed.codePointCount(0, trimmed.length()) > 200) {
            throw new ItemException(HttpStatus.BAD_REQUEST, "name is too long (200 characters at most)");
        }
        Item item = new Item(nextId++, trimmed);
        items.add(item);
        return item;
    }

    public synchronized void delete(long id) {
        if (!items.removeIf(it -> it.id() == id)) {
            throw new ItemException(HttpStatus.NOT_FOUND, "Not found");
        }
    }
}
