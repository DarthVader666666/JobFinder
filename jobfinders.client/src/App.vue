<script setup>
import "@/assets/main.css";
import Button from "primevue/button";
import InputText from "primevue/inputtext";

import Toast from "primevue/toast";

import PendingModal from "./components/Modals/PendingModal.vue";
import SearchBarModal from "./components/Modals/SearchBarModal.vue";
import FeedbackModal from "./components/Modals/FeedbackModal.vue";
import SettingsModal from "./components/Modals/SettingsModal.vue";
import LogInModal from "./components/Modals/LogInModal.vue";
import SuggestedJobsModal from "./components/Modals/SuggestedJobsModal.vue";
import UserModal from "./components/Modals/UserModal.vue";

import SearchBar from "./components/SearchBar.vue";
import SourcesComponent from "./components/SourcesComponent.vue";
import FilterComponent from "./components/FilterComponent.vue";

import { computed, onBeforeUnmount, onMounted, ref, watch } from "vue";
import { useStore } from "vuex";
import { helper } from "./helper.js";
import { useToast } from "primevue/usetoast";
import { versionChecker } from "./versionChecker.js";
import JobList from "./components/JobList.vue";

const toast = useToast();
const store = useStore();

const usdRate = ref(null);
const eurRate = ref(null);
const rubRate = ref(null);
const showFeedbackModal = ref(false);

const savedJobsShown = computed(() => store.getters.getSavedJobsShown);
const isPending = computed(() => store.getters.getPending);
const isSending = computed(() => store.getters.getSending);
const isJobsEmpty = computed(() => store.getters.isJobsEmpty);
const savedJobs = computed(() => store.getters.getSavedJobsCache);
const firstPage = computed({
  get: () => store.getters.getFirstPage,
  set: (value) => store.commit("setFirstPage", value),
});

const showSearchBarModal = computed({
  get: () => store.getters.getShowSearchBarModal,
  set: (value) => store.commit("setShowSearchBarModal", value),
});

const showSettingsModal = computed({
  get: () => store.getters.getShowSettingsModal,
  set: (value) => store.commit("setShowSettingsModal", value),
});

const showLogInModal = computed({
  get: () => store.getters.getShowLogInModal,
  set: (value) => store.commit("setShowLogInModal", value),
});

const showUserModal = computed({
  get: () => store.getters.getShowUserModal,
  set: (value) => store.commit("setShowUserModal", value),
});

const showSuggestedJobsModal = computed({
  get: () => store.getters.getShowSuggestedJobs,
  set: (value) => store.commit("setShowSuggestedJobs", value),
});

const jobs = computed(() =>
  savedJobsShown.value
    ? store.getters.getSavedJobsCache
    : store.getters.getFilteredJobs,
);

const hasMoreJobs = computed(() => store.getters.getHasMoreJobs);

const isAuthenticated = computed(() => store.getters.getIsAuthenticated);

watch(savedJobs.value, (newValue) => {
  if (!newValue.length) {
    store.dispatch("showSavedJobs", false);
  }
});

onMounted(async () => {
  versionChecker.startChecking(() => {
    store.dispatch("showWarning", {
      toast: toast,
      summary: "Версия сайта устарела",
      detail: "Пожалуйста, обновите страницу",
    });
  });

  window.addEventListener("resize", updateIsMobile);
  await helper.updateCurrencyRates();

  usdRate.value = store.getters.getUsdRate;
  eurRate.value = store.getters.getEurRate;
  rubRate.value = store.getters.getRubRate;

  await store;
  await store.dispatch("checkAuthentication", { toast: toast });

  if (isAuthenticated.value) {
    await store.dispatch("getAutosearch", { toast: toast });
  }

  helper.scrollUp();
});

onBeforeUnmount(() => {
  window.removeEventListener("resize", updateIsMobile);
});

function updateIsMobile() {
  if (window.innerWidth > 500) {
    if (showSearchBarModal.value) {
      showSearchBarModal.value = false;
    }

    if (showSettingsModal.value) {
      showSettingsModal.value = false;
    }
  }
}

function handleShowFeedbackModal(value) {
  showFeedbackModal.value = value;
}

function showLogInModalHandler(value) {
  showLogInModal.value = value;
}

async function showUserModalHandler(value) {
  showUserModal.value = value;
}

function resetFirstPage() {
  firstPage.value = 0;
}

function showSavedJobsHandler() {
  if (savedJobs.value.length > 0) {
    store.dispatch("showSavedJobs");
    resetFirstPage();
  }
}

async function handleShowSuggestedJobs(value) {
  await store.dispatch("downloadSuggestedJobs", { toast: toast });
  showSuggestedJobsModal.value = value;
}

async function downloadMoreJobs() {
  await store.dispatch("downloadJobs", {
    toast: toast,
    moreJobs: hasMoreJobs.value,
  });
}

function handleLogOut() {
  if (window.confirm("Вы уверены, что хотите выйти?")) {
    store.dispatch("logOut", { toast: toast });
    showUserModalHandler(false);
  }
}
</script>

<template>
  <Toast style="width: 320px; z-index: 3" />
  <div class="header">
    <div class="title">
      <span style="font-size: 1.6rem">Find Your Job</span>
      <span style="font-size: 0.9rem">Поиск работы в РБ</span>
    </div>
    <div style="display: flex; align-items: center; gap: 10px">
      <Button
        :icon="`pi ${isSending ? 'pi-spinner pi-spin' : 'pi-send'}`"
        :disabled="isSending"
        rounded
        severity="secondary"
        title="Оставить отзыв"
        @click="handleShowFeedbackModal(true)"
      >
      </Button>
      <Button
        :style="
          savedJobsShown
            ? { background: 'white', opacity: 0.9 }
            : { background: 'lightgray', opacity: 0.6 }
        "
        rounded
        severity="secondary"
        icon="pi pi-bookmark"
        :label="`${savedJobs.length || ''}`"
        @click="showSavedJobsHandler"
      ></Button>
      <div v-if="isAuthenticated" style="display: flex; gap: 10px">
        <Button
          icon="pi pi-user"
          severity="secondary"
          rounded
          @click="showUserModalHandler(true)"
        ></Button>
        <Button
          icon="pi pi-bell"
          severity="secondary"
          rounded
          @click="handleShowSuggestedJobs(true)"
        ></Button>
      </div>
      <Button
        v-if="!isAuthenticated"
        icon="pi pi-cog"
        severity="secondary"
        rounded
        @click="showLogInModalHandler(true)"
      ></Button>

      <div class="rates">
        <span>USD: {{ usdRate }}</span>
        <span>EUR: {{ eurRate }}</span>
        <span>RUR: {{ Math.round(rubRate * 100) / 10000 }}</span>
      </div>
    </div>
  </div>
  <div v-if="false" class="search-job">
    <InputText placeholder="Поиск по списку"></InputText>
  </div>
  <div class="main">
    <div class="settings" :class="{ mobileVisible: isJobsEmpty }">
      <SearchBar
        @resetFirstPage="resetFirstPage"
        @downloadMoreJobs="downloadMoreJobs"
      ></SearchBar>
      <div class="sources-and-filter">
        <SourcesComponent
          :disableSources="savedJobsShown"
          @resetFirstPage="resetFirstPage"
        ></SourcesComponent>
        <hr />
        <FilterComponent
          :disableFilter="savedJobsShown"
          @resetFirstPage="resetFirstPage"
        ></FilterComponent>
      </div>
    </div>
    <JobList
      class="job-list"
      :toast="toast"
      :jobs="jobs"
      :firstPage="firstPage"
      :savedJobsShown="savedJobsShown"
      :class="{ mobileVisible: isJobsEmpty }"
    ></JobList>
  </div>
  <div class="settings-buttons" :class="{ mobileVisible: isJobsEmpty }">
    <Button v-if="hasMoreJobs" rounded severity="info" @click="downloadMoreJobs"
      >Ещё</Button
    >
    <Button rounded @click="helper.scrollUp()"
      ><i class="pi pi-arrow-up"></i
    ></Button>
    <Button rounded @click="store.commit('setShowSearchBarModal', true)"
      ><i class="pi pi-search"></i
    ></Button>
    <Button rounded @click="store.commit('setShowSettingsModal', true)"
      ><i class="pi pi-sliders-h"></i
    ></Button>
  </div>
  <SearchBarModal
    v-model:visible="showSearchBarModal"
    :resetFirstPage="resetFirstPage"
  ></SearchBarModal>
  <SettingsModal
    :disableModal="savedJobsShown"
    v-model:visible="showSettingsModal"
    :resetFirstPage="resetFirstPage"
  ></SettingsModal>
  <FeedbackModal
    v-model:visible="showFeedbackModal"
    :toast="toast"
    @handleShowFeedbackModal="handleShowFeedbackModal"
  ></FeedbackModal>
  <LogInModal
    v-model:visible="showLogInModal"
    :toast="toast"
    @showLogInModalHandler="showLogInModalHandler"
  ></LogInModal>
  <UserModal
    v-if="isAuthenticated"
    v-model:visible="showUserModal"
    :toast="toast"
    @handleLogOut="handleLogOut"
    @handleUserModalClose="showUserModalHandler(false)"
  ></UserModal>
  <SuggestedJobsModal
    v-model:visible="showSuggestedJobsModal"
    @handleShowSUggestedJobs="handleShowSuggestedJobs"
  >
  </SuggestedJobsModal>
  <PendingModal v-model:visible="isPending"></PendingModal>
</template>

<style scoped>
.header {
  display: flex;
  justify-content: space-between;
  width: 100%;
  padding: 10px 15px 15px 15px;
  position: fixed;
  z-index: 1;
  top: 0;
  background: linear-gradient(
    to bottom,
    var(--BACKGROUND-COLOR) 0%,
    var(--BACKGROUND-COLOR) 0%,
    transparent 100%
  );

  :deep(.p-button-icon) {
    font-size: 1.3rem;
  }
}

.title {
  display: flex;
  flex-direction: column;
  gap: 5px;
  color: rgb(16, 185, 129);
  text-shadow: 2px 2px 4px rgba(0, 0, 0, 0.7);
  width: 35%;
  min-width: 160px;
}

.rates {
  display: flex;
  flex-direction: column;
  padding-left: 20px;
  color: rgb(230, 230, 230);
}

.search-job {
  position: sticky;
  top: 10px;
  display: flex;
  gap: 10px;
  padding: 10px;
  justify-content: center;

  input {
    width: 300px;
    box-shadow: 1px 1px 10px rgba(0, 0, 0, 0.3);
  }
}

.main {
  padding: 86px 20px 20px 20px;
  display: flex;
  flex-direction: row;
  gap: 40px;
}

.settings {
  position: sticky;
  top: 94px;
  align-self: flex-start;
  min-width: 180px;
  width: 25%;
  min-width: 290px;
}

.settings-buttons {
  display: none;
  position: fixed;
  bottom: 50px;
  right: 20px;
  opacity: 0.7;
  z-index: 1;

  button {
    width: 60px;
    height: 60px;
    i {
      font-size: 1.4rem;
    }
  }
}

.job-list {
  width: 50%;
  padding-bottom: 230px;
  min-width: 320px;
}

.sources-and-filter {
  padding: 15px;
  text-align: center;
  background: white;
  border-radius: 10px;
}

@media (max-width: 600px) {
  .main {
    padding: 0px;
    justify-content: center;
  }

  .job-list {
    padding-top: 70px;
    width: 98%;
  }

  .settings {
    display: none;
  }

  .rates {
    display: none;
  }

  .settings.mobileVisible {
    padding-top: 80px;
    width: 100%;
    display: block;
  }

  .settings-buttons {
    display: flex;
    flex-direction: column;
    gap: 15px;
  }

  .settings-buttons.mobileVisible {
    display: none;
  }

  .job-list.mobileVisible {
    display: none;
  }
}
</style>
