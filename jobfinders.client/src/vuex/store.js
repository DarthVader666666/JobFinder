import { createStore } from "vuex";
import { helper } from "@/helper";

const store = createStore({
  state: {
    serverUrl: import.meta.env.VITE_API_URL,
    environment: import.meta.env.VITE_API_ENV,
    nbrbCurrRateUrl: "https://api.nbrb.by/exrates/rates?periodicity=",
    pending: false,
    sending: false,
    showSearchBarModal: false,
    showSettingsModal: false,
    showLogInModal: false,
    showAccountModal: false,
    finders: [
      {
        img: "rabotaby_logo.png",
        source: "RabotaBy",
        active: true,
      },
      {
        img: "pracaby_logo.png",
        source: "PracaBy",
        active: true,
      },

      {
        img: "bebee_logo.png",
        source: "BeBee",
        active: true,
      },
      {
        img: "joblum_logo.png",
        source: "Joblum",
        active: true,
      },
      {
        img: "belmeta_logo.png",
        source: "Belmeta",
        active: true,
      },
      {
        img: "rework_logo.png",
        source: "Rework",
        active: true,
      },
      {
        img: "gsz_logo.png",
        source: "GSZ",
        active: true,
      },
      {
        img: "hh_logo.png",
        source: "HeadHunter",
        active: true,
      },
    ],
    filter: {
      exactTitle: false,
      orderBySalary: false,
      groupBySource: false,
    },
    request: {
      speciality: "",
      location: "",
    },
    bufferedJobs: [],
    filteredJobs: [],
    savedJobs: [],
    allFindersChecked: true,
    currencies: ["BYN", "$", "€", "₽"],
    apiCurrencies: ["USD", "EUR", "RUB", "KZT", "GEL", "AZN", "UZS"],
    selectedCurrency: "BYN",
    currencyData: {
      date: null,
      rates: null,
    },
    range: [0, 100],
    rangeMultiplier: 50,
    infinity: 100000000,
    savedJobsShown: false,
    abortController: null,
    firstPage: 0,
    rows: 20,
    hasMoreJobs: false,
    isAuthenticated: false,
    autoSearchSetting: null,
    showSuggestedJobs: false,
    suggestedJobs: [],
  },
  getters: {
    getPending(state) {
      return state.pending;
    },
    getSending(state) {
      return state.sending;
    },
    getSpeciality(state) {
      return state.request.speciality;
    },
    getLocation(state) {
      return state.request.location;
    },
    getExactTitle(state) {
      return state.filter.exactTitle;
    },
    getOrderBySalary(state) {
      return state.filter.orderBySalary;
    },
    getGroupBySource(state) {
      return state.filter.groupBySource;
    },
    getFinders(state) {
      return state.finders;
    },
    getBufferedJobs(state) {
      return state.bufferedJobs;
    },
    getFilteredJobs(state) {
      return state.filteredJobs;
    },
    getSavedJobs(state) {
      return state.savedJobs;
    },
    getSavedJobsCache(state) {
      state.savedJobs = JSON.parse(sessionStorage.getItem("savedJobs") || "[]");
      return state.savedJobs;
    },
    getAllFindersChecked(state) {
      return state.finders.every((x) => x.active);
    },
    getShowSearchBarModal(state) {
      return state.showSearchBarModal;
    },
    getShowSettingsModal(state) {
      return state.showSettingsModal;
    },
    getShowAccountModal(state) {
      return state.showAccountModal;
    },
    getJobsRequest(state, getters) {
      return {
        sources: state.finders.filter((f) => f.active).map((f) => f.source),
        speciality: state.request.speciality.trim(),
        location: state.request.location.trim(),
        salary: {
          min: state.range[0] * getters.getRangeMultiplier,
          max:
            state.range[1] === 100
              ? state.infinity
              : state.range[1] * getters.getRangeMultiplier,
          currency: state.selectedCurrency,
        },
        moreJobs: false,
      };
    },
    getSelectedCurrency(state) {
      return state.selectedCurrency;
    },
    getCurrencyData(state) {
      return state.currencyData;
    },
    getUsdRate(state) {
      return state.currencyData.rates.find((x) => x.Cur_Abbreviation === "USD")
        .Cur_OfficialRate;
    },
    getEurRate(state) {
      return state.currencyData.rates.find((x) => x.Cur_Abbreviation === "EUR")
        .Cur_OfficialRate;
    },
    getRubRate(state) {
      return state.currencyData.rates.find((x) => x.Cur_Abbreviation === "RUB")
        .Cur_OfficialRate;
    },
    getRange(state) {
      return state.range;
    },
    getRangeMultiplier(state) {
      if (state.selectedCurrency === "₽") {
        return state.rangeMultiplier * 100;
      } else if (state.selectedCurrency === "BYN") {
        return state.rangeMultiplier * 3;
      } else {
        return state.rangeMultiplier;
      }
    },
    getSavedJobsShown(state) {
      return state.savedJobsShown;
    },
    isJobsEmpty(state) {
      var jobs = state.savedJobsShown ? state.savedJobs : state.filteredJobs;
      return jobs.length === 0;
    },
    getFirstPage(state) {
      return state.firstPage;
    },
    getRows(state) {
      return state.rows;
    },
    getHasMoreJobs(state) {
      return state.hasMoreJobs;
    },
    getShowLogInModal(state) {
      return state.showLogInModal;
    },
    getIsAuthenticated(state) {
      return state.isAuthenticated;
    },
    // User
    getAutoSearchSetting(state) {
      if (state.autoSearchSetting) return state.autoSearchSetting;
      return JSON.parse(sessionStorage.getItem("autoSearchSetting"));
    },
    getShowSuggestedJobs(state) {
      return state.showSuggestedJobs;
    },
    getSuggestedJobs(state) {
      if (state.suggestedJobs) return state.suggestedJobs;
      return JSON.parse(sessionStorage.getItem("suggestedJobs"));
    },
  },
  mutations: {
    setPending(state, value) {
      state.pending = value;
    },
    setSending(state, value) {
      state.sending = value;
    },
    setSpeciality(state, value) {
      state.request.speciality = value;
    },
    setLocation(state, value) {
      state.request.location = value;
    },
    setExactTitle(state, value) {
      state.filter.exactTitle = value;
    },
    setOrderBySalary(state, value) {
      state.filter.orderBySalary = value;
    },
    setGroupBySource(state, value) {
      state.filter.groupBySource = value;
    },
    checkFinder(state, payload) {
      const finder = state.finders.find((x) => x.source === payload.source);
      finder.active = payload.active;
    },
    setBufferedJobs(state, value) {
      state.bufferedJobs = [];
      state.bufferedJobs.push(...value);
    },
    setFilteredJobs(state, value) {
      state.filteredJobs = [];
      state.filteredJobs.push(...value);
    },
    setSavedJobs(state, value) {
      state.savedJobs = value;
    },
    setSavedJobsCache(state, value) {
      state.savedJobs = value;
      sessionStorage.setItem("savedJobs", JSON.stringify(value));
    },
    setAllFindersChecked(state, value) {
      state.allFindersChecked = value;

      state.finders.forEach((x) => {
        x.active = value;
      });
    },
    setShowSearchBarModal(state, value) {
      state.showSearchBarModal = value;
    },
    setShowSettingsModal(state, value) {
      state.showSettingsModal = value;
    },
    setShowAccountModal(state, value) {
      state.showAccountModal = value;
    },
    setSelectedCurrency(state, value) {
      state.selectedCurrency = value;
    },
    setCurrencyData(state, value) {
      const now = new Date();
      const currentDate = new Date(
        now.getFullYear(),
        now.getMonth(),
        now.getDate(),
      );
      state.currencyData.date = currentDate;
      state.currencyData.rates = value;
      state.currencyData.rates.push({
        Cur_Abbreviation: "BYN",
        Cur_OfficialRate: 1,
        Cur_Scale: 1,
      });
    },
    setRange(state, value) {
      state.range = value;
    },
    setSavedJobsShown(state, value) {
      state.savedJobsShown = value;
    },
    setAbortController(state, value) {
      state.abortController = value;
    },
    setFirstPage(state, value) {
      state.firstPage = value;
    },
    setRows(state, value) {
      state.rows = value;
    },
    setHasMoreJobs(state, value) {
      state.hasMoreJobs = value;
    },
    setShowLogInModal(state, value) {
      state.showLogInModal = value;
    },
    // User mutations
    setIsAuthenticated(state, value) {
      state.isAuthenticated = value;
    },
    setAutoSearchSetting(state, value) {
      sessionStorage.setItem("autoSearchSetting", JSON.stringify(value));
      state.autoSearchSetting = value;
    },
    setShowSuggestedJobs(state, value) {
      state.showSuggestedJobs = value;
    },
    setSuggestedJobs(state, value) {
      sessionStorage.setItem("suggestedJobs", JSON.stringify(value));
      state.suggestedJobs = value;
    },
  },
  actions: {
    async getFetch({ commit }, { url, usePending, func }) {
      if (usePending) {
        commit("setPending", true);
      }
      return await helper.api
        .get(url, {
          headers: { "Content-Type": "application/json" },
        })
        .then(async (response) => {
          if (response.status === 200) {
            func(response.data);
          }
        })
        .catch((error) => {
          if (error.response) {
            return { status: error.response.status };
          }
        })
        .finally(() => {
          if (usePending) {
            commit("setPending", false);
          }
        });
    },
    async downloadJobs({ state, commit, dispatch, getters }, payload) {
      if (state.abortController) {
        state.abortController.abort();
      }

      const abortController = new AbortController();
      commit("setAbortController", abortController);
      commit("setPending", true);

      var jobsRequest = getters.getJobsRequest;
      jobsRequest.moreJobs = payload.moreJobs;

      try {
        const response = await helper.api.post(
          `${state.serverUrl}/jobs/getjobs`,
          jobsRequest,
          {
            signal: abortController.signal,
            headers: { "Content-Type": "application/json" },
          },
        );

        if (response.status === 200) {
          commit("setFilteredJobs", response.data.jobGroups);
          commit("setBufferedJobs", response.data.jobGroups);
          commit("setHasMoreJobs", response.data.hasMoreJobs);
          helper.convertSalaries(state.selectedCurrency);
          helper.checkSavedJobs();
          dispatch("updateFilteredJobs");
          dispatch("showSavedJobs", false);

          dispatch("showSuccess", {
            toast: payload.toast,
            summary: "OK",
            detail: `Найдено совпадений: ${response.data.jobGroups.length}`,
          });
          helper.scrollUp();
        }
      } catch (error) {
        if (helper.api.isCancel(error)) {
          store.dispatch("showInfo", {
            toast: payload.toast,
            summary: "Поиск прерван",
            detail: "Отменено пользователем",
          });
          return;
        }

        if (error.response) {
          commit("setFilteredJobs", [
            error.response.data.errorText ?? error.response.data,
          ]);

          if (error.response.status === 500) {
            store.dispatch("showError", {
              toast: payload.toast,
              summary: "Ошибка сервера",
              detail: `${error.response.error}`,
            });
          }
        }
      } finally {
        commit("setAbortController", null);
        commit("setPending", false);
      }
    },

    showSuccess(_, { toast, summary, detail, life = 2000 }) {
      toast.add({
        severity: "success",
        summary: summary,
        detail: detail,
        life: life,
      });
    },
    showError(_, { toast, summary, detail }) {
      toast.add({
        severity: "error",
        summary: summary,
        detail: detail,
        life: 5000,
      });
    },
    showInfo(_, { toast, summary, detail }) {
      toast.add({
        severity: "info",
        summary: summary,
        detail: detail,
        life: 2000,
      });
    },
    showWarning(_, { toast, summary, detail }) {
      toast.add({
        severity: "warn",
        summary: summary,
        detail: detail,
        life: 5000,
      });
    },
    async downloadCurrencyRates({ state, commit, dispatch }, toast) {
      async function getRates(periodicity) {
        try {
          const response = await helper.api.get(
            `${state.nbrbCurrRateUrl}${periodicity}`,
            {
              headers: { "Content-Type": "application/json" },
            },
          );

          if (response.status === 200) {
            return response.data.filter((x) =>
              state.apiCurrencies.includes(x.Cur_Abbreviation),
            );
          }

          return [];
        } catch (error) {
          if (error.response) {
            dispatch("showError", {
              toast: toast,
              summary: "Error",
              detail: "Не обновились курсы валют",
            });
          }

          return [];
        }
      }

      var rates = [...(await getRates(0)), ...(await getRates(1))];
      commit("setCurrencyData", rates);
    },
    updateFilteredJobs({ state, commit }) {
      var jobs = [];
      const activeSources = state.finders
        .filter((f) => f.active)
        .map((f) => f.source);

      state.bufferedJobs
        .filter((jobGroup) =>
          activeSources.some((finderSource) =>
            jobGroup.map((job) => job.source).includes(finderSource),
          ),
        )
        .forEach((ja) =>
          jobs.push(ja.filter((x) => activeSources.includes(x.source))),
        );

      const keys = Object.keys(state.filter) ?? [];

      keys.forEach((key) => {
        if (!state.filter[key]) {
          return;
        }
        if (key === "exactTitle") {
          jobs = jobs.filter((jobGroup) => {
            const specialityParts = state.request.speciality
              .split(/[ -]/)
              .map((x) => x.toLowerCase());
            const titleParts = jobGroup[0].title
              .split(/[ -]/)
              .map((x) => x.toLowerCase());

            return specialityParts.some((sp) =>
              titleParts.some((tp) => tp.includes(sp)),
            );
          });
        }

        if (key === "orderBySalary") {
          jobs = jobs.sort((xGroup, yGroup) => {
            const xSalary = xGroup.find((x) => x.salary)?.salary;
            const ySalary = yGroup.find((y) => y.salary)?.salary;
            return (ySalary?.max ?? 0) - (xSalary?.max ?? 0);
          });
        }

        if (key === "groupBySource") {
          jobs = jobs.sort((x, y) => x[0].source.localeCompare(y[0].source));
        }
      });

      if (state.range[0]) {
        const minRange = state.range[0] * this.getters.getRangeMultiplier;
        const maxRange =
          state.range[1] < 100
            ? state.range[1] * this.getters.getRangeMultiplier
            : state.infinity;

        jobs = jobs.filter(
          (jobGroup) =>
            jobGroup[0].salary?.currency &&
            (jobGroup[0].salary?.min === jobGroup[0].salary?.max
              ? jobGroup[0].salary?.min >= minRange
              : true) &&
            jobGroup[0].salary?.min <= maxRange &&
            jobGroup[0].salary?.max >= minRange &&
            (jobGroup[0].salary?.min <= maxRange
              ? true
              : jobGroup[0].salary?.max <= maxRange),
        );
      } else {
        jobs = jobs.filter(
          (jobGroup) =>
            !jobGroup[0].salary ||
            jobGroup[0].salary?.max <=
              (state.range[1] === 100
                ? state.infinity
                : state.range[1] * this.getters.getRangeMultiplier),
        );
      }

      commit("setFilteredJobs", jobs);
    },
    addSavedJob({ state, commit, dispatch }, { savedJob, toast }) {
      state.savedJobs.push(savedJob);
      helper.checkUncheckSavedJob(savedJob);

      if (state.isAuthenticated) {
        helper.api
          .post(`${state.serverUrl}/account/saveJob`, savedJob, {
            headers: { "Content-Type": "application/json" },
          })
          .then((response) => {
            if (response.status === 200) {
              commit("setSavedJobs", state.savedJobs);
            }
          })
          .catch((error) => {
            if (error.response) {
              dispatch("showError", {
                toast: toast,
                summary: "Ошибка",
                detail: `${error.response.data.errorText}`,
              });
            }
          });
      } else {
        commit("setSavedJobsCache", state.savedJobs);
      }
    },
    removeSavedJob({ state, commit, dispatch }, { job, toast }) {
      state.savedJobs.splice(state.savedJobs.indexOf(job), 1);
      helper.checkUncheckSavedJob(job);

      if (state.isAuthenticated) {
        helper.api
          .delete(`${state.serverUrl}/account/removeSavedJob`, {
            data: job,
            headers: { "Content-Type": "application/json" },
          })
          .then((response) => {
            if (response.status === 200) {
              commit("setSavedJobs", state.savedJobs);
            }
          })
          .catch((error) => {
            if (error.response) {
              dispatch("showError", {
                toast: toast,
                summary: "Ошибка",
                detail: `${error.response.data.errorText}`,
              });
            }
          });
      } else {
        commit("setSavedJobsCache", state.savedJobs);
      }
    },
    showSavedJobs({ state, commit }, value) {
      value === undefined
        ? commit("setSavedJobsShown", !state.savedJobsShown)
        : commit("setSavedJobsShown", value);

      if (state.savedJobsShown) {
        window.scrollTo({ top: 0, behavior: "smooth" });
      }
    },
    async sendComment({ state, commit, dispatch }, { request, toast }) {
      commit("setSending", true);
      await helper.api
        .post(`${state.serverUrl}/user/sendComment`, request, {
          headers: { "Content-Type": "application/json" },
        })
        .then(async (response) => {
          if (response.status === 200) {
            dispatch("showSuccess", {
              toast: toast,
              summary: "Спасибо!",
              detail: "Сообщение отправлено",
            });
          }
        })
        .catch((error) => {
          if (error.response) {
            dispatch("showError", {
              toast: toast,
              summary: "Ошибка",
              detail: "Не удалось отправить сообщение",
            });
          }
        })
        .finally(() => {
          commit("setSending", false);
        });
    },
    async sendCode({ state, dispatch }, { email, toast }) {
      return helper.api
        .post(
          `${state.serverUrl}/auth/sendCode`,
          {},
          {
            headers: {
              Email: email,
            },
          },
        )
        .then((response) => response)
        .catch((error) => {
          if (error.response) {
            dispatch("showError", {
              toast: toast,
              summary: "Ошибка",
              detail: `${error.response.data?.errorText ?? "Не удалось отправить код подтверждения"}`,
            });
          }

          return error.response;
        });
    },
    async signUp({ state, dispatch }, { email, password, toast }) {
      return helper.api
        .post(
          `${state.serverUrl}/auth/signUp`,
          {},
          {
            headers: {
              Email: email,
              Password: password,
            },
          },
        )
        .then((response) => response)
        .catch((error) => {
          if (error.response) {
            dispatch("showError", {
              toast: toast,
              summary: "Ошибка",
              detail: `${error.response.data.errorText}`,
            });
          }

          return error.response;
        });
    },
    async signInWithCode({ state, dispatch, commit }, { email, code, toast }) {
      return helper.api
        .post(
          `${state.serverUrl}/auth/signInWithCode`,
          {},
          {
            headers: {
              Email: email,
              Code: code,
            },
            withCredentials: true,
          },
        )
        .then((response) => {
          if (response.status === 200) {
            sessionStorage.clear();
            commit("setIsAuthenticated", true);
            commit("setAutoSearchSetting", response.data.autoSearchSetting);
            commit("setSavedJobsShown", false);
            commit("setFilteredJobs", []);
            dispatch("downloadSavedJobs", { toast: toast });
            dispatch("showSuccess", {
              toast: toast,
              summary: "Добро пожаловать",
              detail: `Вы вошли как ${response.data.name ?? response.data.email}`,
            });
          }
          return response;
        })
        .catch((error) => {
          if (error.response) {
            dispatch("showError", {
              toast: toast,
              summary: "Ошибка",
              detail: `${error.response.data.errorText}`,
            });
          }

          return error.response;
        });
    },
    async signInWithPassword(
      { state, commit, dispatch },
      { email, password, toast },
    ) {
      return helper.api
        .post(
          `${state.serverUrl}/auth/signInWithPassword`,
          {},
          {
            headers: {
              Email: email,
              Password: password,
            },
            withCredentials: true,
          },
        )
        .then((response) => {
          if (response.status === 200) {
            sessionStorage.clear();
            commit("setIsAuthenticated", true);
            commit("setAutoSearchSetting", response.data.autoSearchSetting);
            commit("setSavedJobsShown", false);
            commit("setFilteredJobs", []);
            dispatch("downloadSavedJobs", { toast: toast });
            dispatch("showSuccess", {
              toast: toast,
              summary: "Добро пожаловать",
              detail: `Вы вошли как ${response.data.name ?? response.data.email}`,
            });
          }
          return response;
        })
        .catch((error) => {
          if (error.response) {
            dispatch("showError", {
              toast: toast,
              summary: "Ошибка",
              detail: `${error.response.data.errorText}`,
            });
          }

          return error.response;
        });
    },
    async logOut({ state, commit, dispatch }, { toast }) {
      return helper.api
        .post(`${state.serverUrl}/auth/logOut`)
        .then((response) => {
          if (response.status === 200) {
            commit("setIsAuthenticated", false);
            commit("setAutoSearchSetting", {});
            commit("setSavedJobs", []);
            commit("setFilteredJobs", []);
            commit("setSavedJobsShown", false);
            sessionStorage.clear();
            dispatch("showSuccess", {
              toast: toast,
              summary: "Выход произошел успешно",
              detail: `Пользователь ${response.data.name} вышел из системы`,
            });
          }
          return response;
        })
        .catch((error) => {
          if (error.response) {
            dispatch("showError", {
              toast: toast,
              summary: "Ошибка",
              detail: `${error.response.data.errorText}`,
            });
          }

          return error.response;
        });
    },
    async checkAuthentication({ state, commit, dispatch }, { toast }) {
      return helper.api
        .get(`${state.serverUrl}/auth/checkAuthentication`)
        .then((response) => {
          if (response.status === 200) {
            commit("setIsAuthenticated", response.data.isAuthenticated);
          }
        })
        .catch((error) => {
          if (error.response.status === 401) {
            commit("setIsAuthenticated", error.response.data.isAuthenticated);
          } else {
            dispatch("showError", {
              toast: toast,
              summary: "Ошибка",
              detail: "Ошибка проверки аутентификации",
            });
          }
        });
    },
    // User actions
    async setAutosearch({ state, dispatch, commit }, { toast, request }) {
      return helper.api
        .post(`${state.serverUrl}/account/setAutosearch`, request)
        .then((response) => {
          if (response.status === 200) {
            commit("setAutoSearchSetting", response.data);
            dispatch("showSuccess", {
              toast: toast,
              summary: "Сохранено",
              detail: "Настройки автопоиска сохранены",
            });
          }
        })
        .catch((error) => {
          if (error.response) {
            dispatch("showError", {
              toast: toast,
              summary: "Ошибка",
              detail: `${error.response.data.errorText}`,
            });
          }
        });
    },
    async getAutosearch({ state, dispatch, commit }, { toast }) {
      return helper.api
        .get(`${state.serverUrl}/account/getAutosearch`)
        .then((response) => {
          if (response.status === 200) {
            commit("setAutoSearchSetting", response.data);
          }
        })
        .catch((error) => {
          if (error.response) {
            dispatch("showError", {
              toast: toast,
              summary: "Ошибка",
              detail: `${error.response.data.errorText}`,
            });
          }
        });
    },
    async downloadSuggestedJobs({ state, dispatch, commit }, { toast }) {
      helper.api
        .get(`${state.serverUrl}/account/getSuggestedJobs`)
        .then((response) => {
          if (response.status === 200) {
            commit("setSuggestedJobs", response.data);
          }
        })
        .catch((error) => {
          if (error.response) {
            dispatch("showError", {
              toast: toast,
              summary: "Ошибка",
              detail: `${error.response.data.errorText}`,
            });
          }
        });
    },
    async downloadSavedJobs({ state, dispatch, commit }, { toast }) {
      helper.api
        .get(`${state.serverUrl}/account/getSavedJobs`)
        .then((response) => {
          if (response.status === 200) {
            commit("setSavedJobs", response.data);
          }
        })
        .catch((error) => {
          if (error.response) {
            dispatch("showError", {
              toast: toast,
              summary: "Ошибка",
              detail: `${error.response.data.errorText}`,
            });
          }
        });
    },
  },
});

export default store;
