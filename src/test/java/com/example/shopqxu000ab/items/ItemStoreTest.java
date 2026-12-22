package com.example.shopqxu000ab.items;

import static org.assertj.core.api.Assertions.assertThat;
import static org.assertj.core.api.Assertions.assertThatThrownBy;

import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import java.util.concurrent.TimeUnit;
import org.junit.jupiter.api.Test;

class ItemStoreTest {

    @Test
    void createsListsAndDeletes() {
        ItemStore store = new ItemStore();
        Item milk = store.create("  Milk  ");
        assertThat(milk).isEqualTo(new Item(1, "Milk"));
        assertThat(store.list()).containsExactly(milk);
        store.delete(milk.id());
        assertThat(store.list()).isEmpty();
        assertThatThrownBy(() -> store.delete(milk.id())).hasMessage("Not found");
    }

    @Test
    void rejectsMissingAndLongNames() {
        ItemStore store = new ItemStore();
        assertThatThrownBy(() -> store.create(null)).hasMessage("name is required");
        assertThatThrownBy(() -> store.create("   ")).hasMessage("name is required");
        assertThatThrownBy(() -> store.create("é".repeat(201))).hasMessageContaining("too long");
        assertThat(store.create("é".repeat(200)).name()).hasSize(200);
    }

    @Test
    void givesUniqueIdsUnderConcurrency() throws InterruptedException {
        ItemStore store = new ItemStore();
        try (ExecutorService pool = Executors.newFixedThreadPool(8)) {
            for (int i = 0; i < 50; i++) {
                pool.submit(() -> store.create("x"));
            }
            pool.shutdown();
            assertThat(pool.awaitTermination(10, TimeUnit.SECONDS)).isTrue();
        }
        assertThat(store.list().stream().map(Item::id).distinct()).hasSize(50);
    }
}
