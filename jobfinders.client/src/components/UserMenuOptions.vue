<script setup>
import Button from "primevue/button";
import { computed } from "vue";
import { useStore } from "vuex";

const props = defineProps({
  isAuthenticated: {
    type: Boolean,
    default: false,
  },
  modal: {
    type: Boolean,
    default: false,
  },
});

const emit = defineEmits([
  "showFeedbackModalHandler",
  "showLogInModalHandler",
  "showAccountModalHandler",
  "showSuggestedJobsHandler",
]);

const store = useStore();
const isSending = computed(() => store.getters.getSending);
</script>
<template>
  <div :class="props.modal ? 'user-menu-modal' : 'user-menu'">
    <Button
      :icon="`pi ${isSending ? 'pi-spinner pi-spin' : 'pi-send'}`"
      :disabled="isSending"
      rounded
      severity="secondary"
      :label="props.modal ? 'Оставить отзыв' : ''"
      title="Оставить отзыв"
      @click="emit('showFeedbackModalHandler', true)"
    >
    </Button>
    <Button
      v-if="!props.isAuthenticated"
      icon="pi pi-sign-in"
      severity="secondary"
      rounded
      title="Вход / Регистрация"
      :label="props.modal ? 'Вход / Регистрация' : ''"
      @click="emit('showLogInModalHandler', true)"
    ></Button>
    <div
      v-if="props.isAuthenticated"
      :class="props.modal ? 'user-menu-modal' : 'user-menu'"
    >
      <Button
        icon="pi pi-user"
        severity="secondary"
        rounded
        title="Личный кабинет"
        :label="props.modal ? 'Личный кабинет' : ''"
        @click="emit('showAccountModalHandler', true)"
      ></Button>
      <Button
        icon="pi pi-bell"
        severity="secondary"
        rounded
        title="Подобранные вакансии"
        :label="props.modal ? 'Подобранные вакансии' : ''"
        @click="emit('showSuggestedJobsHandler', true)"
      ></Button>
    </div>
  </div>
</template>

<style scoped>
.user-menu-modal {
  display: flex;
  flex-direction: column;
  gap: 6px;
}

.user-menu {
  display: flex;
  align-items: center;
  gap: 10px;
}

@media (max-width: 600px) {
  .user-menu {
    display: none;
  }
}
</style>
