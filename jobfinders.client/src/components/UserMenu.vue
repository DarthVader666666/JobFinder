<script setup>
import Button from "primevue/button";
import Dialog from "primevue/dialog";
import { computed, ref } from "vue";
import { useStore } from "vuex";
import FeedbackModal from "./Modals/FeedbackModal.vue";
import LogInModal from "./Modals/LogInModal.vue";
import AccountModal from "./Modals/AccountModal.vue";
import SuggestedJobsModal from "./Modals/SuggestedJobsModal.vue";
import UserMenuOptions from "./UserMenuOptions.vue";

const props = defineProps({
  toast: {
    type: Object,
    default: null,
  },
  isAuthenticated: {
    type: Boolean,
    default: false,
  },
  savedJobsShown: {
    type: Boolean,
    default: false,
  },
  savedJobsLength: {
    type: Number,
    default: 0,
  },
});

const emit = defineEmits(["showSavedJobsHandler"]);

const store = useStore();

const showLogInModal = computed({
  get: () => store.getters.getShowLogInModal,
  set: (value) => store.commit("setShowLogInModal", value),
});

const showAccountModal = computed({
  get: () => store.getters.getShowAccountModal,
  set: (value) => store.commit("setShowAccountModal", value),
});

const showSuggestedJobsModal = computed({
  get: () => store.getters.getShowSuggestedJobs,
  set: (value) => store.commit("setShowSuggestedJobs", value),
});

const showUserMenuModal = ref(false);
const showFeedbackModal = ref(false);

function showFeedbackModalHandler(value) {
  showFeedbackModal.value = value;
  showUserMenuModal.value = false;
}

function showLogInModalHandler(value) {
  showLogInModal.value = value;
  showUserMenuModal.value = false;
}

async function showAccountModalHandler(value) {
  showAccountModal.value = value;
  showUserMenuModal.value = false;
}

function handleLogOut() {
  if (window.confirm("Вы уверены, что хотите выйти?")) {
    store.dispatch("logOut", { toast: props.toast });
    showAccountModalHandler(false);
    showUserMenuModal.value = false;
  }
}

async function showSuggestedJobsHandler(value) {
  await store.dispatch("downloadSuggestedJobs", { toast: props.toast });
  showSuggestedJobsModal.value = value;
  showUserMenuModal.value = false;
}

function showSavedJobs() {
  emit("showSavedJobsHandler");
}
</script>
<template>
  <Button
    :style="
      props.savedJobsShown
        ? { background: 'white', opacity: 0.9 }
        : { background: 'lightgray', opacity: 0.6 }
    "
    rounded
    severity="secondary"
    icon="pi pi-bookmark"
    title="Сохраненные вакансии"
    :label="`${props.savedJobsLength || ''}`"
    @click="showSavedJobs"
  ></Button>
  <UserMenuOptions
    :isAuthenticated="props.isAuthenticated"
    @showFeedbackModalHandler="showFeedbackModalHandler"
    @showLogInModalHandler="showLogInModalHandler"
    @showAccountModalHandler="showAccountModalHandler"
    @showSuggestedJobsHandler="showSuggestedJobsHandler"
  ></UserMenuOptions>
  <Dialog modal :draggable="false" v-model:visible="showUserMenuModal">
    <template #header>Меню</template>
    <UserMenuOptions
      :modal="showUserMenuModal"
      :isAuthenticated="props.isAuthenticated"
      @showFeedbackModalHandler="showFeedbackModalHandler"
      @showLogInModalHandler="showLogInModalHandler"
      @showAccountModalHandler="showAccountModalHandler"
      @showSuggestedJobsHandler="showSuggestedJobsHandler"
    ></UserMenuOptions>
  </Dialog>

  <div class="burger">
    <Button
      icon="pi pi-align-justify"
      severity="secondary"
      rounded
      @click="
        () => {
          showUserMenuModal = true;
        }
      "
    ></Button>
  </div>

  <FeedbackModal
    v-model:visible="showFeedbackModal"
    :toast="toast"
    @handleShowFeedbackModal="showFeedbackModalHandler"
  ></FeedbackModal>
  <LogInModal
    v-model:visible="showLogInModal"
    :toast="toast"
    @showLogInModalHandler="showLogInModalHandler"
  ></LogInModal>
  <AccountModal
    v-if="isAuthenticated"
    v-model:visible="showAccountModal"
    :toast="toast"
    @handleLogOut="handleLogOut"
    @handleAccountModalClose="showAccountModalHandler(false)"
  ></AccountModal>
  <SuggestedJobsModal
    v-model:visible="showSuggestedJobsModal"
    :toast="props.toast"
    @handleShowSuggestedJobs="showSuggestedJobsHandler"
  >
  </SuggestedJobsModal>
</template>
<style scoped>
.burger {
  display: none;
}

@media (max-width: 600px) {
  .burger {
    display: block;
  }
}
</style>
